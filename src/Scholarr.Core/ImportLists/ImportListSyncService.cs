using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.ImportLists
{
    public class ImportListSyncService : IExecute<ImportListSyncCommand>
    {
        private readonly IImportListFactory _importListFactory;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly IFetchAndParseImportList _listFetcherAndParser;
        private readonly ISearchForNewWork _workSearch;
        private readonly ISearchForNewAuthor _authorSearch;
        private readonly IProvideWorkInfo _workInfoProxy;
        private readonly IAuthorService _authorService;
        private readonly IWorkService _workService;
        private readonly IEditionService _editionService;
        private readonly IAddAuthorService _addAuthorService;
        private readonly IAddWorkService _addWorkService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public ImportListSyncService(IImportListFactory importListFactory,
                                     IImportListExclusionService importListExclusionService,
                                     IFetchAndParseImportList listFetcherAndParser,
                                     ISearchForNewWork workSearch,
                                     ISearchForNewAuthor authorSearch,
                                     IProvideWorkInfo workInfoProxy,
                                     IAuthorService authorService,
                                     IWorkService workService,
                                     IEditionService editionService,
                                     IAddAuthorService addAuthorService,
                                     IAddWorkService addWorkService,
                                     IEventAggregator eventAggregator,
                                     IManageCommandQueue commandQueueManager,
                                     Logger logger)
        {
            _importListFactory = importListFactory;
            _importListExclusionService = importListExclusionService;
            _listFetcherAndParser = listFetcherAndParser;
            _workSearch = workSearch;
            _authorSearch = authorSearch;
            _workInfoProxy = workInfoProxy;
            _authorService = authorService;
            _workService = workService;
            _editionService = editionService;
            _addAuthorService = addAuthorService;
            _addWorkService = addWorkService;
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        private List<Work> SyncAll()
        {
            if (_importListFactory.AutomaticAddEnabled().Empty())
            {
                _logger.Debug("No import lists with automatic add enabled");

                return new List<Work>();
            }

            _logger.ProgressInfo("Starting Import List Sync");

            var listItems = _listFetcherAndParser.Fetch().ToList();

            return ProcessListItems(listItems);
        }

        private List<Work> SyncList(ImportListDefinition definition)
        {
            _logger.ProgressInfo($"Starting Import List Refresh for List {definition.Name}");

            var listItems = _listFetcherAndParser.FetchSingleList(definition).ToList();

            return ProcessListItems(listItems);
        }

        private List<Work> ProcessListItems(List<ImportListItemInfo> items)
        {
            var processed = new List<Work>();
            var authorsToAdd = new List<Author>();
            var worksToAdd = new List<Work>();

            if (items.Count == 0)
            {
                _logger.ProgressInfo("No list items to process");

                return new List<Work>();
            }

            _logger.ProgressInfo("Processing {0} list items", items.Count);

            var reportNumber = 1;

            var listExclusions = _importListExclusionService.All();

            foreach (var report in items)
            {
                _logger.ProgressTrace("Processing list item {0}/{1}", reportNumber, items.Count);

                reportNumber++;

                var importList = _importListFactory.Get(report.ImportListId);

                if (report.Work.IsNotNullOrWhiteSpace() || report.EditionForeignId.IsNotNullOrWhiteSpace())
                {
                    if (report.EditionForeignId.IsNullOrWhiteSpace() || report.AuthorForeignId.IsNullOrWhiteSpace() || report.WorkForeignId.IsNullOrWhiteSpace())
                    {
                        if (!TryMap(report, MapWorkReport))
                        {
                            continue;
                        }
                    }

                    ProcessWorkReport(importList, report, listExclusions, worksToAdd, authorsToAdd);
                }
                else if (report.Author.IsNotNullOrWhiteSpace() || report.AuthorForeignId.IsNotNullOrWhiteSpace())
                {
                    if (report.AuthorForeignId.IsNullOrWhiteSpace())
                    {
                        if (!TryMap(report, MapAuthorReport))
                        {
                            continue;
                        }
                    }

                    ProcessAuthorReport(importList, report, listExclusions, authorsToAdd);
                }
            }

            var addedAuthors = _addAuthorService.AddAuthors(authorsToAdd, false);
            var addedWorks = _addWorkService.AddWorks(worksToAdd, false);

            _logger.ProgressInfo("Import List Sync Completed. Items found: {0}, Researchers added: {1}, Works added: {2}", items.Count, authorsToAdd.Count, worksToAdd.Count);

            var toRefresh = addedAuthors.Select(x => x.Id).Concat(addedWorks.Select(x => x.Author.Value.Id)).Distinct().ToList();
            if (toRefresh.Any())
            {
                _commandQueueManager.Push(new BulkRefreshAuthorCommand(toRefresh, true));
            }

            return processed;
        }

        private bool TryMap(ImportListItemInfo report, Action<ImportListItemInfo> map)
        {
            try
            {
                map(report);
                return true;
            }
            catch (MetadataProviderException ex)
            {
                _logger.Warn(ex, "Skipping list item {0} - {1}: metadata lookup failed", report.Author, report.Work);
                return false;
            }
        }

        private void MapWorkReport(ImportListItemInfo report)
        {
            if (report.AuthorForeignId.IsNotNullOrWhiteSpace() && report.WorkForeignId.IsNotNullOrWhiteSpace())
            {
                return;
            }

            if (report.EditionForeignId.IsNotNullOrWhiteSpace())
            {
                // check the local DB
                var edition = _editionService.GetEditionByForeignEditionId(report.EditionForeignId);

                if (edition != null)
                {
                    var work = edition.Work.Value;
                    report.WorkForeignId = work.ForeignBookId;
                    report.Work = edition.Title;
                    report.Author ??= work.AuthorMetadata.Value.Name;
                    report.AuthorForeignId ??= work.AuthorMetadata.Value.ForeignAuthorId;
                    return;
                }

                var remoteWork = _workSearch.SearchByOpenAlexId(report.EditionForeignId).FirstOrDefault();

                if (remoteWork == null)
                {
                    _logger.Debug($"Nothing found for edition [{report.EditionForeignId}]");
                    report.EditionForeignId = null;
                    return;
                }

                _logger.Trace($"Mapped {report.EditionForeignId} to [{remoteWork.ForeignBookId}] {remoteWork.Title}");

                report.WorkForeignId = remoteWork.ForeignBookId;
                report.Work = remoteWork.Title;
                report.Author ??= remoteWork.AuthorMetadata.Value.Name;
                report.AuthorForeignId ??= remoteWork.AuthorMetadata.Value.ForeignAuthorId;
            }
            else if (report.WorkForeignId.IsNotNullOrWhiteSpace())
            {
                var mappedWork = _workInfoProxy.GetWorkInfo(report.WorkForeignId);

                report.WorkForeignId = mappedWork.Item2.ForeignBookId;
                report.Work = mappedWork.Item2.Title;
                report.AuthorForeignId = mappedWork.Item3.First().ForeignAuthorId;
            }
            else
            {
                var mappedWork = _workSearch.SearchForNewWork(report.Work, report.Author, false).FirstOrDefault();

                if (mappedWork == null)
                {
                    _logger.Trace($"Nothing found for {report.Author} - {report.Work}");
                    return;
                }

                _logger.Trace($"Mapped Book {report.Work} by Author {report.Author} to [{mappedWork.ForeignBookId}] {mappedWork.Title}");

                report.WorkForeignId = mappedWork.ForeignBookId;
                report.Work = mappedWork.Title;
                report.Author ??= mappedWork.AuthorMetadata.Value.Name;
                report.AuthorForeignId ??= mappedWork.AuthorMetadata.Value.ForeignAuthorId;
            }
        }

        private void ProcessWorkReport(ImportListDefinition importList, ImportListItemInfo report, List<ImportListExclusion> listExclusions, List<Work> worksToAdd, List<Author> authorsToAdd)
        {
            // Check to see if work in DB
            var existingWork = _workService.FindById(report.WorkForeignId);

            // Check to see if work excluded
            var excludedWork = listExclusions.SingleOrDefault(s => s.ForeignId == report.WorkForeignId);

            // Check to see if author excluded
            var excludedAuthor = listExclusions.SingleOrDefault(s => s.ForeignId == report.AuthorForeignId);

            if (excludedWork != null)
            {
                _logger.Debug("{0} [{1}] Rejected due to list exclusion", report.EditionForeignId, report.Work);
                return;
            }

            if (excludedAuthor != null)
            {
                _logger.Debug("{0} [{1}] Rejected due to list exclusion for parent author", report.EditionForeignId, report.Work);
                return;
            }

            if (existingWork != null)
            {
                _logger.Debug("{0} [{1}] Rejected, Book Exists in DB.  Ensuring Book and Author monitored.", report.EditionForeignId, report.Work);

                if (importList.ShouldMonitorExisting && importList.ShouldMonitor != ImportListMonitorType.None)
                {
                    if (!existingWork.Monitored)
                    {
                        _workService.SetWorkMonitored(existingWork.Id, true);

                        if (importList.ShouldMonitor == ImportListMonitorType.SpecificBook)
                        {
                            _commandQueueManager.Push(new BookSearchCommand(new List<int> { existingWork.Id }));
                        }
                    }

                    var existingAuthor = existingWork.Author.Value;
                    var doSearch = false;

                    if (importList.ShouldMonitor == ImportListMonitorType.EntireAuthor)
                    {
                        if (existingAuthor.Books.Value.Any(x => !x.Monitored))
                        {
                            doSearch = true;
                            _workService.SetMonitored(existingAuthor.Books.Value.Select(x => x.Id), true);
                        }
                    }

                    if (!existingAuthor.Monitored)
                    {
                        doSearch = true;
                        existingAuthor.Monitored = true;
                        _authorService.UpdateAuthor(existingAuthor);
                    }

                    if (doSearch)
                    {
                        _commandQueueManager.Push(new MissingBookSearchCommand(existingAuthor.Id));
                    }
                }

                return;
            }

            // Append Work if not already in DB or already on add list
            if (worksToAdd.All(s => s.ForeignBookId != report.WorkForeignId))
            {
                var monitored = importList.ShouldMonitor != ImportListMonitorType.None;

                var toAddAuthor = new Author
                {
                    Monitored = monitored,
                    MonitorNewItems = importList.MonitorNewItems,
                    RootFolderPath = importList.RootFolderPath,
                    QualityProfileId = importList.ProfileId,
                    MetadataProfileId = importList.MetadataProfileId,
                    Tags = importList.Tags,
                    AddOptions = new AddAuthorOptions
                    {
                        SearchForMissingBooks = importList.ShouldSearch,
                        Monitored = monitored,
                        Monitor = monitored ? MonitorTypes.All : MonitorTypes.None
                    }
                };

                if (report.AuthorForeignId != null && report.Author != null)
                {
                    toAddAuthor = ProcessAuthorReport(importList, report, listExclusions, authorsToAdd);
                }

                var toAdd = new Work
                {
                    ForeignBookId = report.WorkForeignId,
                    Monitored = monitored,
                    AnyEditionOk = true,
                    Editions = new List<Edition>(),
                    Author = toAddAuthor,
                    AddOptions = new AddWorkOptions
                    {
                        // Only search for new work for existing authors
                        // New author searches are triggered by SearchForMissingBooks
                        SearchForNewBook = importList.ShouldSearch && toAddAuthor.Id > 0
                    }
                };

                if (report.EditionForeignId.IsNotNullOrWhiteSpace())
                {
                    toAdd.Editions.Value.Add(new Edition
                    {
                        ForeignEditionId = report.EditionForeignId,
                        Monitored = true
                    });
                }

                if (importList.ShouldMonitor == ImportListMonitorType.SpecificBook && toAddAuthor.AddOptions != null)
                {
                    Debug.Assert(toAddAuthor.Id == 0, "new author added but ID is not 0");
                    toAddAuthor.AddOptions.BooksToMonitor.Add(toAdd.ForeignBookId);
                }

                worksToAdd.Add(toAdd);
            }
        }

        private void MapAuthorReport(ImportListItemInfo report)
        {
            var mappedAuthor = _authorSearch.SearchForNewAuthor(report.Author).FirstOrDefault();

            if (mappedAuthor == null)
            {
                _logger.Trace($"Nothing found for {report.Author}");
                return;
            }

            _logger.Trace($"Mapped {report.Author} to [{mappedAuthor.Metadata.Value.Name}]");

            report.Author = mappedAuthor.Metadata.Value.Name;
            report.AuthorForeignId = mappedAuthor.Metadata.Value.ForeignAuthorId;
        }

        private Author ProcessAuthorReport(ImportListDefinition importList, ImportListItemInfo report, List<ImportListExclusion> listExclusions, List<Author> authorsToAdd)
        {
            if (report.AuthorForeignId == null)
            {
                return null;
            }

            // Check to see if author in DB
            var existingAuthor = _authorService.FindById(report.AuthorForeignId);

            // Check to see if author excluded
            var excludedAuthor = listExclusions.SingleOrDefault(s => s.ForeignId == report.AuthorForeignId);

            // Check to see if author in import
            var existingImportAuthor = authorsToAdd.Find(i => i.ForeignAuthorId == report.AuthorForeignId);

            if (excludedAuthor != null)
            {
                _logger.Debug("{0} [{1}] Rejected due to list exclusion", report.AuthorForeignId, report.Author);
                return null;
            }

            if (existingAuthor != null)
            {
                _logger.Debug("{0} [{1}] Rejected, Author Exists in DB.  Ensuring Author monitored", report.AuthorForeignId, report.Author);

                if (importList.ShouldMonitorExisting && !existingAuthor.Monitored)
                {
                    existingAuthor.Monitored = true;
                    _authorService.UpdateAuthor(existingAuthor);
                }

                return existingAuthor;
            }

            if (existingImportAuthor != null)
            {
                _logger.Debug("{0} [{1}] Rejected, Author Exists in Import.", report.AuthorForeignId, report.Author);

                // One list may want only a paper and another the researcher with all works
                if (report.ListWorks == ListWorksTypes.All)
                {
                    existingImportAuthor.ListWorks = ListWorksTypes.All;
                }

                return existingImportAuthor;
            }

            var monitored = importList.ShouldMonitor != ImportListMonitorType.None;

            var toAdd = new Author
            {
                Metadata = new AuthorMetadata
                {
                    ForeignAuthorId = report.AuthorForeignId,
                    Name = report.Author
                },
                Monitored = monitored,
                MonitorNewItems = importList.MonitorNewItems,
                ListWorks = report.ListWorks,
                RootFolderPath = importList.RootFolderPath,
                QualityProfileId = importList.ProfileId,
                MetadataProfileId = importList.MetadataProfileId,
                Tags = importList.Tags,
                AddOptions = new AddAuthorOptions
                {
                    SearchForMissingBooks = importList.ShouldSearch,
                    Monitored = monitored,
                    Monitor = monitored ? MonitorTypes.All : MonitorTypes.None
                }
            };

            authorsToAdd.Add(toAdd);

            return toAdd;
        }

        public void Execute(ImportListSyncCommand message)
        {
            var processed = message.DefinitionId.HasValue ? SyncList(_importListFactory.Get(message.DefinitionId.Value)) : SyncAll();

            _eventAggregator.PublishEvent(new ImportListSyncCompleteEvent(processed));
        }
    }
}
