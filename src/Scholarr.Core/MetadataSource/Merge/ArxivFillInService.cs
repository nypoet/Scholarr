using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource.Arxiv;
using Scholarr.Core.MetadataSource.OpenAlex;

namespace Scholarr.Core.MetadataSource.Merge
{
    // After a researcher's refresh, asks arXiv about their works that have an arXiv ID and no recent
    // saved answer, up to 100 per request, saves the answers and merges them (MetadataMerger). An
    // answer is asked again after 180 days, and an ID arXiv did not know after 30. Monitored works
    // are asked about every week, so a new arXiv version is found and downloaded soon (#99).
    public class ArxivFillInService : IExecute<FillInFromArxivCommand>, IHandle<ResearcherRefreshCompleteEvent>
    {
        public static readonly TimeSpan RecheckFound = TimeSpan.FromDays(180);
        public static readonly TimeSpan RecheckNotFound = TimeSpan.FromDays(30);
        public static readonly TimeSpan RecheckMonitored = TimeSpan.FromDays(7);

        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IProviderRecordRepository _repository;
        private readonly IArxivProxy _arxiv;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public ArxivFillInService(IWorkService workService,
                                  IWorkVersionService workVersionService,
                                  IProviderRecordRepository repository,
                                  IArxivProxy arxiv,
                                  IManageCommandQueue commandQueueManager,
                                  Logger logger)
        {
            _workService = workService;
            _workVersionService = workVersionService;
            _repository = repository;
            _arxiv = arxiv;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public void Handle(ResearcherRefreshCompleteEvent message)
        {
            _commandQueueManager.Push(new FillInFromArxivCommand(message.Researcher.Id));
        }

        public void Execute(FillInFromArxivCommand message)
        {
            var works = _workService.GetWorksByResearcher(message.ResearcherId);
            var workVersions = _workVersionService.GetWorkVersionsByWork(works.Select(b => b.Id)).ToLookup(e => e.WorkId);

            var candidates = works
                .Select(b => (Work: b, WorkVersion: MetadataMerger.MainWorkVersion(workVersions[b.Id]), Id: MetadataMerger.ArxivId(b)))
                .Where(x => x.Id != null)
                .ToList();

            var saved = _repository.Find(MetadataMerger.Arxiv, candidates.Select(x => x.Id)).ToDictionary(r => r.Identifier);

            // Also ask once for an arXiv copy that has no version yet (#62), such as the copies a
            // library gets on its first refresh after the update, even when the saved answer is recent.
            // Ask within a week about a copy whose date is a bare day: a refresh used to replace arXiv's
            // date and time with OpenAlex's date (#114). A few old papers really are dated midnight.
            bool LacksVersion(WorkVersion copy, ProviderRecord record) =>
                copy.ArxivVersion == null || (copy.ReleaseDate?.TimeOfDay == TimeSpan.Zero && IsStale(record, true));

            var due = candidates.Where(x => !saved.TryGetValue(x.Id, out var record) || IsStale(record, x.Work.Monitored) ||
                                            (record.Found && workVersions[x.Work.Id].Any(e => IsArxivCopy(e, x.Id) && LacksVersion(e, record))))
                .ToList();

            if (!due.Any())
            {
                return;
            }

            var changedWorks = new List<Work>();
            var changedWorkVersions = new List<WorkVersion>();

            foreach (var batch in due.Chunk(ArxivProxy.MaxIdsPerCall))
            {
                List<ArxivEntry> entries;

                try
                {
                    entries = _arxiv.GetEntries(batch.Select(x => x.Id));
                }
                catch (Exception ex) when (ex is MetadataProviderException || ex is HttpException)
                {
                    // Paused after refusals, or unreachable: try again after the next refresh
                    _logger.Warn("Stopped filling in works from arXiv: {0}", ex.Message);
                    break;
                }

                var found = entries.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());

                foreach (var (work, workVersion, id) in batch)
                {
                    var record = saved.TryGetValue(id, out var existing) ? existing : new ProviderRecord { Provider = MetadataMerger.Arxiv, Identifier = id };
                    var entry = found.TryGetValue(id, out var match) ? match : null;
                    Update(record, entry);
                    _repository.Upsert(record);
                    saved[id] = record;

                    if (MetadataMerger.Merge(work, workVersion, record) && !changedWorks.Contains(work))
                    {
                        changedWorks.Add(work);
                        changedWorkVersions.Add(workVersion);
                    }

                    var arxivCopy = workVersions[work.Id].FirstOrDefault(e => IsArxivCopy(e, id));

                    if (UpdateArxivCopy(arxivCopy, entry) && !changedWorkVersions.Contains(arxivCopy))
                    {
                        changedWorkVersions.Add(arxivCopy);
                    }
                }
            }

            _workService.UpdateMany(changedWorks);
            _workVersionService.UpdateMany(changedWorkVersions.Where(e => e != null).ToList());

            _logger.Info("Asked arXiv about {0} works; filled in {1}", due.Count, changedWorks.Count);
        }

        // By the end of its key: a copy that came from a merged preprint keeps that work's key (#100)
        private static bool IsArxivCopy(WorkVersion copy, string arxivId)
        {
            return copy.ForeignVersionId?.EndsWith(OpenAlexMapper.ArxivKey(string.Empty, arxivId)) == true;
        }

        // The arXiv copy (#62) is the latest version: its number, date and PDF. A newer vN
        // replaces the older one in place.
        public static bool UpdateArxivCopy(WorkVersion copy, ArxivEntry entry)
        {
            if (copy == null || entry == null || entry.Version < 1)
            {
                return false;
            }

            var pdfUrl = $"https://arxiv.org/pdf/{entry.Id}v{entry.Version}";
            var date = entry.Updated ?? entry.Published;

            if (copy.ArxivVersion == entry.Version && copy.PdfUrl == pdfUrl && copy.ReleaseDate == date)
            {
                return false;
            }

            copy.ArxivVersion = entry.Version;
            copy.PdfUrl = pdfUrl;
            copy.ReleaseDate = date ?? copy.ReleaseDate;
            copy.VersionType = VersionType.Preprint;
            copy.IsOpenAccess = true;

            return true;
        }

        public static bool IsStale(ProviderRecord record, bool monitored)
        {
            var recheckFound = monitored ? RecheckMonitored : RecheckFound;

            return record.Checked < DateTime.UtcNow - (record.Found ? recheckFound : RecheckNotFound);
        }

        private static void Update(ProviderRecord record, ArxivEntry entry)
        {
            record.Checked = DateTime.UtcNow;
            record.Found = entry != null;
            record.ReleaseDate = entry?.Published;
            record.Overview = entry?.Summary;
            record.Comment = entry?.Comment;

            // An arXiv copy does not make the work a preprint hosted by arXiv: the published
            // version may be elsewhere, so type and publisher are left to OpenAlex
            record.WorkType = null;
            record.Publisher = null;
            record.PageCount = 0;
        }
    }
}
