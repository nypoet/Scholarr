using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.History;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    // Brings a preprint that was merged into its published paper back as a work of its own (#101),
    // from what MergePreprintsService saved. The refresh queued at the end fills in the rest.
    public class SplitWorkService : IExecute<SplitWorkCommand>
    {
        private readonly IWorkMergeRepository _repository;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IResearcherService _researcherService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IRenameWorkFileService _renameWorkFileService;
        private readonly IHistoryService _historyService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public SplitWorkService(IWorkMergeRepository repository,
                                IWorkService workService,
                                IWorkVersionService workVersionService,
                                IResearcherService researcherService,
                                IMediaFileService mediaFileService,
                                IRenameWorkFileService renameWorkFileService,
                                IHistoryService historyService,
                                IManageCommandQueue commandQueueManager,
                                IEventAggregator eventAggregator,
                                Logger logger)
        {
            _repository = repository;
            _workService = workService;
            _workVersionService = workVersionService;
            _researcherService = researcherService;
            _mediaFileService = mediaFileService;
            _renameWorkFileService = renameWorkFileService;
            _historyService = historyService;
            _commandQueueManager = commandQueueManager;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Execute(SplitWorkCommand message)
        {
            var published = _workService.GetWork(message.BookId);
            var merge = _repository.FindFor(new[] { published.ForeignWorkId })
                .FirstOrDefault(m => m.ForeignWorkId == message.ForeignBookId && m.MergedInto == published.ForeignWorkId);

            if (merge == null)
            {
                _logger.Warn("{0} has no merged preprint {1} to split off", published, message.ForeignBookId);
                return;
            }

            // First: if anything below fails, the next refresh still brings the preprint back
            merge.Split = true;
            _repository.Update(merge);

            if (_workService.FindById(merge.ForeignWorkId) == null)
            {
                Split(merge, published);
            }

            _logger.ProgressInfo("Split off the preprint {0}", merge.Title);
        }

        private void Split(WorkMerge merge, Work published)
        {
            var publishedHome = _researcherService.GetResearcherByMetadataId(published.ResearcherMetadataId);
            var home = _researcherService.FindById(merge.ForeignResearcherId) ?? publishedHome;
            var preprint = Restore(merge, published, home);

            _workService.InsertMany(new List<Work> { preprint });

            var files = MoveCopiesAndFiles(merge, preprint, published);

            var history = _historyService.GetByWork(published.Id, null).Where(h => merge.HistoryIds.Contains(h.Id)).ToList();
            history.ForEach(h =>
            {
                h.WorkId = preprint.Id;
                h.ResearcherId = home.Id;
            });
            _historyService.UpdateMany(history);
            _repository.MoveExtraFilesOf(files.Select(f => f.Id), preprint.Id);

            // The arXiv number goes too when it came with the preprint
            if (!_workVersionService.GetWorkVersionsByWork(published.Id).Any(c => MergedWorksService.IsArxivCopy(c, published.ArxivId)))
            {
                published.ArxivId = null;
            }

            published.Monitored = merge.MergedIntoMonitored;
            _workService.UpdateMany(new List<Work> { published });

            if (files.Any() && home.Id != publishedHome.Id)
            {
                files.ForEach(f => f.Researcher = home);
                _renameWorkFileService.RenameFiles(files, home);
            }

            foreach (var work in _workService.GetWorks(new[] { published.Id, preprint.Id }))
            {
                _eventAggregator.PublishEvent(new WorkEditedEvent(work, work));
            }

            _commandQueueManager.Push(new BulkRefreshBookCommand(new List<int> { published.Id, preprint.Id }));
        }

        private Work Restore(WorkMerge merge, Work published, Researcher home)
        {
            var authors = new List<Work> { published };
            _workService.LoadWorkAuthors(authors);

            // Another work may have been given the key in the meantime; then the preprint gets a new one
            var isKeyFree = _workService.GetAllWorks().All(b => !string.Equals(b.Citekey, merge.Citekey, StringComparison.OrdinalIgnoreCase));

            return new Work
            {
                ForeignWorkId = merge.ForeignWorkId,
                TitleSlug = merge.ForeignWorkId,
                Title = merge.Title,
                CleanTitle = Parser.Parser.CleanResearcherName(merge.Title),
                ReleaseDate = merge.ReleaseDate,
                WorkType = "preprint",
                ArxivId = published.ArxivId,
                Citekey = isKeyFree ? merge.Citekey : null,
                Monitored = merge.Monitored,
                AnyVersionOk = true,
                Added = DateTime.UtcNow,
                Researcher = home,
                ResearcherMetadataId = home.ResearcherMetadataId,
                AddOptions = new AddWorkOptions { AddType = published.AddOptions.AddType },
                WorkAuthors = published.WorkAuthors.Value
                    .Select(a => new WorkAuthor { Position = a.Position, Name = a.Name, ForeignResearcherId = a.ForeignResearcherId, Orcid = a.Orcid })
                    .ToList()
            };
        }

        // Returns the files that went back to the preprint
        private List<WorkFile> MoveCopiesAndFiles(WorkMerge merge, Work preprint, Work published)
        {
            var copies = _workVersionService.GetWorkVersionsByWork(published.Id);
            var back = copies.Where(c => c.ForeignVersionId == merge.ForeignWorkId || c.ForeignVersionId.StartsWith(merge.ForeignWorkId + ":")).ToList();
            var kept = copies.Except(back).ToList();
            var files = _mediaFileService.GetFilesByWork(published.Id)
                .Where(f => merge.FileIds.Contains(f.Id) || back.Any(c => c.Id == f.VersionId))
                .ToList();

            if (back.Any())
            {
                back.ForEach(c => c.WorkId = preprint.Id);
                _workVersionService.UpdateMany(back);
            }
            else
            {
                // The paper had all of its copies already. The refresh replaces this one with the real ones.
                back.Add(new WorkVersion
                {
                    WorkId = preprint.Id,
                    ForeignVersionId = merge.ForeignWorkId,
                    TitleSlug = merge.ForeignWorkId,
                    Title = merge.Title,
                    ReleaseDate = merge.ReleaseDate,
                    VersionType = VersionType.Preprint
                });
                _workVersionService.InsertMany(back);
            }

            var astray = files.Where(f => back.All(c => c.Id != f.VersionId)).ToList();
            astray.ForEach(f => f.VersionId = back.First().Id);
            _mediaFileService.Update(astray);

            ShowOne(back, files);
            ShowOne(kept, _mediaFileService.GetFilesByWork(published.Id));

            return files;
        }

        // Each work shows exactly one version: the one its file is, else what it showed, else the best
        private void ShowOne(List<WorkVersion> copies, List<WorkFile> files)
        {
            if (!copies.Any())
            {
                return;
            }

            _workVersionService.SetMonitored(copies
                .OrderByDescending(c => files.Any(f => f.VersionId == c.Id))
                .ThenByDescending(c => c.Monitored)
                .ThenByDescending(c => c.VersionType)
                .ThenByDescending(c => c.IsOpenAccess)
                .First());
        }
    }
}
