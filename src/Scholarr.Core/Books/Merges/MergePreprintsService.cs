using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Configuration;
using Scholarr.Core.History;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Qualities;
using Scholarr.Core.Queue;

namespace Scholarr.Core.Books
{
    // OpenAlex sometimes lists a preprint and its published paper as two works. The preprint is
    // merged into the paper, so it can be upgraded and shows once (#100).
    public class MergePreprintsService : IExecute<MergePreprintsCommand>, IHandle<ResearcherRefreshCompleteEvent>
    {
        private readonly IWorkMergeRepository _repository;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IResearcherService _researcherService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDeleteMediaFiles _mediaFileDeletionService;
        private readonly IRenameWorkFileService _renameWorkFileService;
        private readonly IHistoryService _historyService;
        private readonly IQueueService _queueService;
        private readonly IConfigService _configService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public MergePreprintsService(IWorkMergeRepository repository,
                                     IWorkService workService,
                                     IWorkVersionService workVersionService,
                                     IResearcherService researcherService,
                                     IMediaFileService mediaFileService,
                                     IDeleteMediaFiles mediaFileDeletionService,
                                     IRenameWorkFileService renameWorkFileService,
                                     IHistoryService historyService,
                                     IQueueService queueService,
                                     IConfigService configService,
                                     IManageCommandQueue commandQueueManager,
                                     IEventAggregator eventAggregator,
                                     Logger logger)
        {
            _repository = repository;
            _workService = workService;
            _workVersionService = workVersionService;
            _researcherService = researcherService;
            _mediaFileService = mediaFileService;
            _mediaFileDeletionService = mediaFileDeletionService;
            _renameWorkFileService = renameWorkFileService;
            _historyService = historyService;
            _queueService = queueService;
            _configService = configService;
            _commandQueueManager = commandQueueManager;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Handle(ResearcherRefreshCompleteEvent message)
        {
            // Low: while it waits for running tasks to finish, others may still start before it
            _commandQueueManager.Push(new MergePreprintsCommand(), CommandPriority.Low);
        }

        public void Execute(MergePreprintsCommand message)
        {
            var works = PreprintMatcher.Possible(_workService.GetAllWorks());

            if (!works.Any())
            {
                return;
            }

            _workService.LoadWorkAuthors(works);
            var copies = _workVersionService.GetWorkVersionsByWork(works.Select(w => w.Id)).ToLookup(e => e.WorkId);
            var split = _repository.All().Where(m => m.Split).Select(m => m.ForeignWorkId).ToHashSet();
            var downloading = _queueService.GetQueue()
                .SelectMany(q => (q.RemoteWork?.Works ?? new List<Work>()).Append(q.Work))
                .Where(b => b != null)
                .Select(b => b.Id)
                .ToHashSet();

            foreach (var (preprint, published) in PreprintMatcher.Find(works, copies))
            {
                if (split.Contains(preprint.ForeignWorkId) || !preprint.AnyVersionOk || !published.AnyVersionOk)
                {
                    continue;
                }

                if (downloading.Contains(preprint.Id) || downloading.Contains(published.Id))
                {
                    _logger.Debug("Not merging {0} into {1} yet, because one of them is downloading", preprint, published);
                    continue;
                }

                try
                {
                    Merge(preprint, published);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Couldn't merge the preprint {0} into {1}", preprint, published);
                }
            }
        }

        private void Merge(Work preprint, Work published)
        {
            var from = _researcherService.GetResearcherByMetadataId(preprint.ResearcherMetadataId);
            var home = _researcherService.GetResearcherByMetadataId(published.ResearcherMetadataId);
            var files = _mediaFileService.GetFilesByWork(preprint.Id);
            var publishedFiles = _mediaFileService.GetFilesByWork(published.Id);

            // First, so that a merge that is interrupted is finished by the next one
            SaveRecord(preprint, published, from, files);

            files = files.Except(RecycleReplaced(from, files, publishedFiles)).ToList();

            MoveCopies(preprint, published, files);

            if (files.Any() && !publishedFiles.Any())
            {
                // As after an import: the version shown is the one the file is
                _workVersionService.SetMonitored(_workVersionService.GetWorkVersion(files.First().VersionId));
            }

            var history = _historyService.GetByWork(preprint.Id, null);
            history.ForEach(h =>
            {
                h.WorkId = published.Id;
                h.ResearcherId = home.Id;
            });
            _historyService.UpdateMany(history);
            _repository.MoveExtraFiles(preprint.Id, published.Id);

            published.Monitored |= preprint.Monitored;
            published.ArxivId = published.ArxivId.IsNotNullOrWhiteSpace() ? published.ArxivId : preprint.ArxivId;

            if (preprint.AddOptions?.AddType == WorkAddType.Manual)
            {
                published.AddOptions.AddType = WorkAddType.Manual;
            }

            _workService.UpdateMany(new List<Work> { published });
            _workService.DeleteMany(new List<Work> { preprint });

            if (files.Any() && from.Id != home.Id)
            {
                // A file that can't be moved stays where it is and keeps its work
                files.ForEach(f => f.Researcher = home);
                _renameWorkFileService.RenameFiles(files, home);
            }

            _logger.Info("Merged the preprint {0} into its published paper {1}", preprint, published);

            var merged = _workService.GetWork(published.Id);
            _eventAggregator.PublishEvent(new WorkEditedEvent(merged, merged));
        }

        private void SaveRecord(Work preprint, Work published, Researcher from, List<WorkFile> files)
        {
            var earlier = _repository.FindFor(new[] { preprint.ForeignWorkId }).FirstOrDefault(m => m.ForeignWorkId == preprint.ForeignWorkId);

            _repository.Upsert(new WorkMerge
            {
                Id = earlier?.Id ?? 0,
                ForeignWorkId = preprint.ForeignWorkId,
                MergedInto = published.ForeignWorkId,
                Merged = DateTime.UtcNow,
                Title = preprint.Title,
                ReleaseDate = preprint.ReleaseDate,
                Citekey = preprint.Citekey,
                ForeignResearcherId = from.ForeignResearcherId,
                Monitored = preprint.Monitored,
                MergedIntoMonitored = published.Monitored,
                FileIds = files.Select(f => f.Id).ToList(),
                HistoryIds = _historyService.GetByWork(preprint.Id, null).Select(h => h.Id).ToList()
            });
        }

        // A preprint's file is replaced by a better one, as in an upgrade, but only when a recycle bin
        // keeps it. Nobody asked for this merge, so it must not delete anything for good.
        private List<WorkFile> RecycleReplaced(Researcher researcher, List<WorkFile> files, List<WorkFile> publishedFiles)
        {
            var better = publishedFiles.Any(f => f.Quality.Quality == Quality.PublishedPDF || f.Quality.Quality == Quality.AcceptedPDF);

            if (!better || _configService.RecycleBin.IsNullOrWhiteSpace())
            {
                return new List<WorkFile>();
            }

            var replaced = files.Where(f => f.Quality.Quality == Quality.PreprintPDF).ToList();
            replaced.ForEach(f => _mediaFileDeletionService.DeleteTrackFile(researcher, f));

            return replaced;
        }

        // The preprint's copies go to the paper, except those it has already. Those are deleted with
        // the preprint, after their files have moved to the paper's own copy.
        private void MoveCopies(Work preprint, Work published, List<WorkFile> files)
        {
            var own = _workVersionService.GetWorkVersionsByWork(published.Id);
            var moved = new List<WorkVersion>();

            foreach (var copy in _workVersionService.GetWorkVersionsByWork(preprint.Id))
            {
                var same = MergedWorksService.SameCopy(copy, own);

                if (same == null)
                {
                    copy.WorkId = published.Id;
                    copy.Monitored = false;
                    moved.Add(copy);
                    continue;
                }

                var filesOfCopy = files.Where(f => f.VersionId == copy.Id).ToList();
                filesOfCopy.ForEach(f => f.VersionId = same.Id);
                _mediaFileService.Update(filesOfCopy);
            }

            _workVersionService.UpdateMany(moved);
        }
    }
}
