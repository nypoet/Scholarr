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
        private readonly ISearchForNewResearcher _researcherSearch;
        private readonly IProvideWorkInfo _workInfoProxy;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IAddResearcherService _addResearcherService;
        private readonly IAddWorkService _addWorkService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public ImportListSyncService(IImportListFactory importListFactory,
                                     IImportListExclusionService importListExclusionService,
                                     IFetchAndParseImportList listFetcherAndParser,
                                     ISearchForNewWork workSearch,
                                     ISearchForNewResearcher researcherSearch,
                                     IProvideWorkInfo workInfoProxy,
                                     IResearcherService researcherService,
                                     IWorkService workService,
                                     IWorkVersionService workVersionService,
                                     IAddResearcherService addResearcherService,
                                     IAddWorkService addWorkService,
                                     IEventAggregator eventAggregator,
                                     IManageCommandQueue commandQueueManager,
                                     Logger logger)
        {
            _importListFactory = importListFactory;
            _importListExclusionService = importListExclusionService;
            _listFetcherAndParser = listFetcherAndParser;
            _workSearch = workSearch;
            _researcherSearch = researcherSearch;
            _workInfoProxy = workInfoProxy;
            _researcherService = researcherService;
            _workService = workService;
            _workVersionService = workVersionService;
            _addResearcherService = addResearcherService;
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
            var researchersToAdd = new List<Researcher>();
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

                if (report.Work.IsNotNullOrWhiteSpace() || report.WorkVersionForeignId.IsNotNullOrWhiteSpace())
                {
                    if (report.WorkVersionForeignId.IsNullOrWhiteSpace() || report.ResearcherForeignId.IsNullOrWhiteSpace() || report.WorkForeignId.IsNullOrWhiteSpace())
                    {
                        if (!TryMap(report, MapWorkReport))
                        {
                            continue;
                        }
                    }

                    ProcessWorkReport(importList, report, listExclusions, worksToAdd, researchersToAdd);
                }
                else if (report.Researcher.IsNotNullOrWhiteSpace() || report.ResearcherForeignId.IsNotNullOrWhiteSpace())
                {
                    if (report.ResearcherForeignId.IsNullOrWhiteSpace())
                    {
                        if (!TryMap(report, MapResearcherReport))
                        {
                            continue;
                        }
                    }

                    ProcessResearcherReport(importList, report, listExclusions, researchersToAdd);
                }
            }

            var addedResearchers = _addResearcherService.AddResearchers(researchersToAdd, false);
            var addedWorks = _addWorkService.AddWorks(worksToAdd, false);

            _logger.ProgressInfo("Import List Sync Completed. Items found: {0}, Researchers added: {1}, Works added: {2}", items.Count, researchersToAdd.Count, worksToAdd.Count);

            var toRefresh = addedResearchers.Select(x => x.Id).Concat(addedWorks.Select(x => x.Researcher.Value.Id)).Distinct().ToList();
            if (toRefresh.Any())
            {
                _commandQueueManager.Push(new BulkRefreshResearcherCommand(toRefresh, true));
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
                _logger.Warn(ex, "Skipping list item {0} - {1}: metadata lookup failed", report.Researcher, report.Work);
                return false;
            }
        }

        private void MapWorkReport(ImportListItemInfo report)
        {
            if (report.ResearcherForeignId.IsNotNullOrWhiteSpace() && report.WorkForeignId.IsNotNullOrWhiteSpace())
            {
                return;
            }

            if (report.WorkVersionForeignId.IsNotNullOrWhiteSpace())
            {
                // check the local DB
                var workVersion = _workVersionService.GetWorkVersionByForeignWorkVersionId(report.WorkVersionForeignId);

                if (workVersion != null)
                {
                    var work = workVersion.Work.Value;
                    report.WorkForeignId = work.ForeignWorkId;
                    report.Work = workVersion.Title;
                    report.Researcher ??= work.ResearcherMetadata.Value.Name;
                    report.ResearcherForeignId ??= work.ResearcherMetadata.Value.ForeignResearcherId;
                    return;
                }

                var remoteWork = _workSearch.SearchByOpenAlexId(report.WorkVersionForeignId).FirstOrDefault();

                if (remoteWork == null)
                {
                    _logger.Debug($"Nothing found for version [{report.WorkVersionForeignId}]");
                    report.WorkVersionForeignId = null;
                    return;
                }

                _logger.Trace($"Mapped {report.WorkVersionForeignId} to [{remoteWork.ForeignWorkId}] {remoteWork.Title}");

                report.WorkForeignId = remoteWork.ForeignWorkId;
                report.Work = remoteWork.Title;
                report.Researcher ??= remoteWork.ResearcherMetadata.Value.Name;
                report.ResearcherForeignId ??= remoteWork.ResearcherMetadata.Value.ForeignResearcherId;
            }
            else if (report.WorkForeignId.IsNotNullOrWhiteSpace())
            {
                var mappedWork = _workInfoProxy.GetWorkInfo(report.WorkForeignId);

                report.WorkForeignId = mappedWork.Item2.ForeignWorkId;
                report.Work = mappedWork.Item2.Title;
                report.ResearcherForeignId = mappedWork.Item3.First().ForeignResearcherId;
            }
            else
            {
                var mappedWork = _workSearch.SearchForNewWork(report.Work, report.Researcher, false).FirstOrDefault();

                if (mappedWork == null)
                {
                    _logger.Trace($"Nothing found for {report.Researcher} - {report.Work}");
                    return;
                }

                _logger.Trace($"Mapped Work {report.Work} by Researcher {report.Researcher} to [{mappedWork.ForeignWorkId}] {mappedWork.Title}");

                report.WorkForeignId = mappedWork.ForeignWorkId;
                report.Work = mappedWork.Title;
                report.Researcher ??= mappedWork.ResearcherMetadata.Value.Name;
                report.ResearcherForeignId ??= mappedWork.ResearcherMetadata.Value.ForeignResearcherId;
            }
        }

        private void ProcessWorkReport(ImportListDefinition importList, ImportListItemInfo report, List<ImportListExclusion> listExclusions, List<Work> worksToAdd, List<Researcher> researchersToAdd)
        {
            // Check to see if work in DB
            var existingWork = _workService.FindById(report.WorkForeignId);

            // Check to see if work excluded
            var excludedWork = listExclusions.SingleOrDefault(s => s.ForeignId == report.WorkForeignId);

            // Check to see if researcher excluded
            var excludedResearcher = listExclusions.SingleOrDefault(s => s.ForeignId == report.ResearcherForeignId);

            if (excludedWork != null)
            {
                _logger.Debug("{0} [{1}] Rejected due to list exclusion", report.WorkVersionForeignId, report.Work);
                return;
            }

            if (excludedResearcher != null)
            {
                _logger.Debug("{0} [{1}] Rejected due to list exclusion for parent researcher", report.WorkVersionForeignId, report.Work);
                return;
            }

            if (existingWork != null)
            {
                _logger.Debug("{0} [{1}] Rejected, Work Exists in DB.  Ensuring Work and Researcher monitored.", report.WorkVersionForeignId, report.Work);

                if (importList.ShouldMonitorExisting && importList.ShouldMonitor != ImportListMonitorType.None)
                {
                    if (!existingWork.Monitored)
                    {
                        _workService.SetWorkMonitored(existingWork.Id, true);

                        if (importList.ShouldMonitor == ImportListMonitorType.SpecificWork)
                        {
                            _commandQueueManager.Push(new WorkSearchCommand(new List<int> { existingWork.Id }));
                        }
                    }

                    var existingResearcher = existingWork.Researcher.Value;
                    var doSearch = false;

                    if (importList.ShouldMonitor == ImportListMonitorType.EntireResearcher)
                    {
                        if (existingResearcher.Works.Value.Any(x => !x.Monitored))
                        {
                            doSearch = true;
                            _workService.SetMonitored(existingResearcher.Works.Value.Select(x => x.Id), true);
                        }
                    }

                    if (!existingResearcher.Monitored)
                    {
                        doSearch = true;
                        existingResearcher.Monitored = true;
                        _researcherService.UpdateResearcher(existingResearcher);
                    }

                    if (doSearch)
                    {
                        _commandQueueManager.Push(new MissingWorkSearchCommand(existingResearcher.Id));
                    }
                }

                return;
            }

            // Append Work if not already in DB or already on add list
            if (worksToAdd.All(s => s.ForeignWorkId != report.WorkForeignId))
            {
                var monitored = importList.ShouldMonitor != ImportListMonitorType.None;

                var toAddResearcher = new Researcher
                {
                    Monitored = monitored,
                    MonitorNewItems = importList.MonitorNewItems,
                    RootFolderPath = importList.RootFolderPath,
                    QualityProfileId = importList.ProfileId,
                    MetadataProfileId = importList.MetadataProfileId,
                    Tags = importList.Tags,
                    AddOptions = new AddResearcherOptions
                    {
                        SearchForMissingWorks = importList.ShouldSearch,
                        Monitored = monitored,
                        Monitor = monitored ? MonitorTypes.All : MonitorTypes.None
                    }
                };

                if (report.ResearcherForeignId != null && report.Researcher != null)
                {
                    toAddResearcher = ProcessResearcherReport(importList, report, listExclusions, researchersToAdd);
                }

                var toAdd = new Work
                {
                    ForeignWorkId = report.WorkForeignId,
                    Monitored = monitored,
                    AnyVersionOk = true,
                    Versions = new List<WorkVersion>(),
                    Researcher = toAddResearcher,
                    AddOptions = new AddWorkOptions
                    {
                        // Only search for new work for existing researchers
                        // New researcher searches are triggered by SearchForMissingBooks
                        SearchForNewWork = importList.ShouldSearch && toAddResearcher.Id > 0
                    }
                };

                if (report.WorkVersionForeignId.IsNotNullOrWhiteSpace())
                {
                    toAdd.Versions.Value.Add(new WorkVersion
                    {
                        ForeignVersionId = report.WorkVersionForeignId,
                        Monitored = true
                    });
                }

                if (importList.ShouldMonitor == ImportListMonitorType.SpecificWork && toAddResearcher.AddOptions != null)
                {
                    Debug.Assert(toAddResearcher.Id == 0, "new researcher added but ID is not 0");
                    toAddResearcher.AddOptions.WorksToMonitor.Add(toAdd.ForeignWorkId);
                }

                worksToAdd.Add(toAdd);
            }
        }

        private void MapResearcherReport(ImportListItemInfo report)
        {
            var mappedResearcher = _researcherSearch.SearchForNewResearcher(report.Researcher).FirstOrDefault();

            if (mappedResearcher == null)
            {
                _logger.Trace($"Nothing found for {report.Researcher}");
                return;
            }

            _logger.Trace($"Mapped {report.Researcher} to [{mappedResearcher.Metadata.Value.Name}]");

            report.Researcher = mappedResearcher.Metadata.Value.Name;
            report.ResearcherForeignId = mappedResearcher.Metadata.Value.ForeignResearcherId;
        }

        private Researcher ProcessResearcherReport(ImportListDefinition importList, ImportListItemInfo report, List<ImportListExclusion> listExclusions, List<Researcher> researchersToAdd)
        {
            if (report.ResearcherForeignId == null)
            {
                return null;
            }

            // Check to see if researcher in DB
            var existingResearcher = _researcherService.FindById(report.ResearcherForeignId);

            // Check to see if researcher excluded
            var excludedResearcher = listExclusions.SingleOrDefault(s => s.ForeignId == report.ResearcherForeignId);

            // Check to see if researcher in import
            var existingImportResearcher = researchersToAdd.Find(i => i.ForeignResearcherId == report.ResearcherForeignId);

            if (excludedResearcher != null)
            {
                _logger.Debug("{0} [{1}] Rejected due to list exclusion", report.ResearcherForeignId, report.Researcher);
                return null;
            }

            if (existingResearcher != null)
            {
                _logger.Debug("{0} [{1}] Rejected, Researcher Exists in DB.  Ensuring Researcher monitored", report.ResearcherForeignId, report.Researcher);

                if (importList.ShouldMonitorExisting && !existingResearcher.Monitored)
                {
                    existingResearcher.Monitored = true;
                    _researcherService.UpdateResearcher(existingResearcher);
                }

                return existingResearcher;
            }

            if (existingImportResearcher != null)
            {
                _logger.Debug("{0} [{1}] Rejected, Researcher Exists in Import.", report.ResearcherForeignId, report.Researcher);

                // One list may want only a paper and another the researcher with all works
                if (report.ListWorks == ListWorksTypes.All)
                {
                    existingImportResearcher.ListWorks = ListWorksTypes.All;
                }

                return existingImportResearcher;
            }

            var monitored = importList.ShouldMonitor != ImportListMonitorType.None;

            var toAdd = new Researcher
            {
                Metadata = new ResearcherMetadata
                {
                    ForeignResearcherId = report.ResearcherForeignId,
                    Name = report.Researcher
                },
                Monitored = monitored,
                MonitorNewItems = importList.MonitorNewItems,
                ListWorks = report.ListWorks,
                RootFolderPath = importList.RootFolderPath,
                QualityProfileId = importList.ProfileId,
                MetadataProfileId = importList.MetadataProfileId,
                Tags = importList.Tags,
                AddOptions = new AddResearcherOptions
                {
                    SearchForMissingWorks = importList.ShouldSearch,
                    Monitored = monitored,
                    Monitor = monitored ? MonitorTypes.All : MonitorTypes.None
                }
            };

            researchersToAdd.Add(toAdd);

            return toAdd;
        }

        public void Execute(ImportListSyncCommand message)
        {
            var processed = message.DefinitionId.HasValue ? SyncList(_importListFactory.Get(message.DefinitionId.Value)) : SyncAll();

            _eventAggregator.PublishEvent(new ImportListSyncCompleteEvent(processed));
        }
    }
}
