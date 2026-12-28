using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Extras;
using Scholarr.Core.History;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.MediaFiles.PdfDetails;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public interface IImportApprovedWorks
    {
        List<ImportResult> Import(List<ImportDecision<LocalWork>> decisions, bool replaceExisting, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto);
    }

    public class ImportApprovedWorks : IImportApprovedWorks
    {
        private static readonly RegexReplace PadNumbers = new RegexReplace(@"\d+", n => n.Value.PadLeft(9, '0'), RegexOptions.Compiled);

        private readonly IUpgradeMediaFiles _workFileUpgrader;
        private readonly IMediaFileService _mediaFileService;
        private readonly IResearcherService _researcherService;
        private readonly IAddResearcherService _addResearcherService;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IExtraService _extraService;
        private readonly IDiskProvider _diskProvider;
        private readonly IHistoryService _historyService;
        private readonly IPdfDetailsService _pdfDetailsService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public ImportApprovedWorks(IUpgradeMediaFiles workFileUpgrader,
                                   IMediaFileService mediaFileService,
                                   IResearcherService researcherService,
                                   IAddResearcherService addResearcherService,
                                   IWorkService workService,
                                   IWorkVersionService workVersionService,
                                   IRootFolderService rootFolderService,
                                   IRecycleBinProvider recycleBinProvider,
                                   IExtraService extraService,
                                   IDiskProvider diskProvider,
                                   IHistoryService historyService,
                                   IPdfDetailsService pdfDetailsService,
                                   IEventAggregator eventAggregator,
                                   IManageCommandQueue commandQueueManager,
                                   Logger logger)
        {
            _workFileUpgrader = workFileUpgrader;
            _mediaFileService = mediaFileService;
            _researcherService = researcherService;
            _addResearcherService = addResearcherService;
            _workService = workService;
            _workVersionService = workVersionService;
            _rootFolderService = rootFolderService;
            _recycleBinProvider = recycleBinProvider;
            _extraService = extraService;
            _diskProvider = diskProvider;
            _historyService = historyService;
            _pdfDetailsService = pdfDetailsService;
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        public List<ImportResult> Import(List<ImportDecision<LocalWork>> decisions, bool replaceExisting, DownloadClientItem downloadClientItem = null, ImportMode importMode = ImportMode.Auto)
        {
            var importResults = new List<ImportResult>();
            var allImportedTrackFiles = new List<WorkFile>();
            var allOldTrackFiles = new List<WorkFile>();
            var addedResearchers = new List<Researcher>();
            var addedWorks = new List<Work>();

            var workDecisions = decisions.Where(e => e.Item.Work != null && e.Approved)
                .GroupBy(e => e.Item.Work.ForeignWorkId).ToList();

            var iDecision = 1;
            foreach (var workDecision in workDecisions)
            {
                _logger.ProgressInfo("Importing work {0}/{1} {2}", iDecision++, workDecisions.Count, workDecision.First().Item.Work);

                var decisionList = workDecision.ToList();

                var researcher = EnsureResearcherAdded(decisionList, addedResearchers);

                if (researcher == null)
                {
                    // failed to add the researcher, carry on with next work
                    continue;
                }

                var work = EnsureWorkAdded(decisionList, addedWorks);

                if (work == null)
                {
                    // failed to add the work, carry on with next one
                    continue;
                }

                var workVersion = EnsureWorkVersionAdded(decisionList);

                if (workVersion == null)
                {
                    // failed to add the version, carry on with next one
                    continue;
                }

                // if (replaceExisting)
                // {
                //     RemoveExistingTrackFiles(researcher, book);
                // }

                // Make sure part numbers are populated for audiobooks
                // If all audio files and all part numbers are zero, set them by filename order
                if (decisionList.All(b => MediaFileExtensions.AudioExtensions.Contains(Path.GetExtension(b.Item.Path)) && b.Item.Part == 0))
                {
                    var part = 1;
                    foreach (var d in decisionList.OrderBy(x => PadNumbers.Replace(x.Item.Path)))
                    {
                        d.Item.Part = part++;
                    }
                }

                // set the correct release to be monitored before importing the new files
                var newRelease = workDecision.First().Item.WorkVersion;
                _logger.Debug("Updating release to {0}", newRelease);
                work.Versions = _workVersionService.SetMonitored(newRelease);

                // Publish work edited event.
                // Deliberately don't put in the old work since we don't want to trigger an AuthorScan.
                _eventAggregator.PublishEvent(new WorkEditedEvent(work, work));
            }

            var qualifiedImports = decisions.Where(c => c.Approved)
                .GroupBy(c => c.Item.Researcher.Id, (i, s) => s
                         .OrderByDescending(c => c.Item.Quality, new QualityModelComparer(s.First().Item.Researcher.QualityProfile))
                         .ThenByDescending(c => c.Item.Size))
                .SelectMany(c => c)
                .ToList();

            _logger.ProgressInfo("Importing {0} files", qualifiedImports.Count);
            _logger.Debug("Importing {0} files. Replace existing: {1}", qualifiedImports.Count, replaceExisting);

            var filesToAdd = new List<WorkFile>(qualifiedImports.Count);
            var trackImportedEvents = new List<TrackImportedEvent>(qualifiedImports.Count);
            var detailsWrittenEvents = new List<PdfDetailsWrittenEvent>();

            foreach (var importDecision in qualifiedImports)
            {
                var localTrack = importDecision.Item;
                var oldFiles = new List<WorkFile>();

                try
                {
                    //check if already imported
                    if (importResults.Where(r => r.ImportDecision.Item.Work.Id == localTrack.Work.Id).Any(r => r.ImportDecision.Item.Part == localTrack.Part))
                    {
                        importResults.Add(new ImportResult(importDecision, "Work has already been imported"));
                        continue;
                    }

                    localTrack.Work.Researcher = localTrack.Researcher;

                    var workFile = new WorkFile
                    {
                        Path = localTrack.Path.CleanFilePath(),
                        Part = localTrack.Part,
                        PartCount = localTrack.PartCount,
                        Size = localTrack.Size,
                        Modified = localTrack.Modified,
                        DateAdded = DateTime.UtcNow,
                        ReleaseGroup = localTrack.ReleaseGroup,
                        Quality = localTrack.Quality,
                        MediaInfo = localTrack.FileTrackInfo.MediaInfo,
                        VersionId = localTrack.WorkVersion.Id,
                        Researcher = localTrack.Researcher,
                        WorkVersion = localTrack.WorkVersion
                    };

                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var grabHistory = _historyService.FindByDownloadId(downloadClientItem.DownloadId)
                            .OrderByDescending(h => h.Date)
                            .FirstOrDefault(h => h.EventType == EntityHistoryEventType.Grabbed);

                        if (Enum.TryParse(grabHistory?.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags flags))
                        {
                            workFile.IndexerFlags = flags;
                        }
                    }
                    else
                    {
                        workFile.IndexerFlags = localTrack.IndexerFlags;
                    }

                    bool copyOnly;
                    switch (importMode)
                    {
                        default:
                        case ImportMode.Auto:
                            copyOnly = downloadClientItem != null && !downloadClientItem.CanMoveFiles;
                            break;
                        case ImportMode.Move:
                            copyOnly = false;
                            break;
                        case ImportMode.Copy:
                            copyOnly = true;
                            break;
                    }

                    if (!localTrack.ExistingFile)
                    {
                        workFile.SceneName = GetSceneReleaseName(downloadClientItem);

                        var moveResult = _workFileUpgrader.UpgradeWorkFile(workFile, localTrack, copyOnly);
                        oldFiles = moveResult.OldFiles;

                        var details = _pdfDetailsService.WriteOnImport(workFile, localTrack.Researcher, localTrack.Work);

                        if (details != null)
                        {
                            detailsWrittenEvents.Add(new PdfDetailsWrittenEvent(workFile, details));
                        }
                    }
                    else
                    {
                        // Delete existing files from the DB mapped to this path
                        var previousFile = _mediaFileService.GetFileWithPath(workFile.Path);

                        if (previousFile != null)
                        {
                            _mediaFileService.Delete(previousFile, DeleteMediaFileReason.ManualOverride);
                        }
                    }

                    filesToAdd.Add(workFile);
                    importResults.Add(new ImportResult(importDecision));

                    if (!localTrack.ExistingFile)
                    {
                        _extraService.ImportTrack(localTrack, workFile, copyOnly);
                    }

                    allImportedTrackFiles.Add(workFile);
                    allOldTrackFiles.AddRange(oldFiles);

                    // create all the import events here, but we can't publish until the trackfiles have been
                    // inserted and ids created
                    trackImportedEvents.Add(new TrackImportedEvent(localTrack, workFile, oldFiles, !localTrack.ExistingFile, downloadClientItem));
                }
                catch (RootFolderNotFoundException e)
                {
                    _logger.Warn(e, "Couldn't import work " + localTrack);
                    _eventAggregator.PublishEvent(new TrackImportFailedEvent(e, localTrack, !localTrack.ExistingFile, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import work, root folder missing."));
                }
                catch (DestinationAlreadyExistsException e)
                {
                    _logger.Warn(e, "Couldn't import work " + localTrack);
                    importResults.Add(new ImportResult(importDecision, "Failed to import work, destination already exists."));
                }
                catch (UnauthorizedAccessException e)
                {
                    _logger.Warn(e, "Couldn't import work " + localTrack);
                    _eventAggregator.PublishEvent(new TrackImportFailedEvent(e, localTrack, !localTrack.ExistingFile, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import work, permissions error"));
                }
                catch (RecycleBinException e)
                {
                    _logger.Warn(e, "Couldn't import work " + localTrack);
                    _eventAggregator.PublishEvent(new TrackImportFailedEvent(e, localTrack, !localTrack.ExistingFile, downloadClientItem));

                    importResults.Add(new ImportResult(importDecision, "Failed to import work, unable to move existing file to the Recycle Bin."));
                }
                catch (Exception e)
                {
                    _logger.Warn(e, "Couldn't import work " + localTrack);
                    importResults.Add(new ImportResult(importDecision, "Failed to import work."));
                }
            }

            var watch = new System.Diagnostics.Stopwatch();
            watch.Start();
            _mediaFileService.AddMany(filesToAdd);
            _logger.Debug("Inserted new trackfiles in {0}ms", watch.ElapsedMilliseconds);

            // now that trackfiles have been inserted and ids generated, publish the import events
            foreach (var trackImportedEvent in trackImportedEvents)
            {
                _eventAggregator.PublishEvent(trackImportedEvent);
            }

            foreach (var detailsWrittenEvent in detailsWrittenEvents)
            {
                _eventAggregator.PublishEvent(detailsWrittenEvent);
            }

            var workImports = importResults.Where(e => e.ImportDecision.Item.Work != null)
                .GroupBy(e => e.ImportDecision.Item.Work.Id).ToList();

            foreach (var workImport in workImports)
            {
                var work = workImport.First().ImportDecision.Item.Work;
                var workVersion = work.Versions.Value.Single(x => x.Monitored);
                var researcher = workImport.First().ImportDecision.Item.Researcher;

                if (workImport.Where(e => e.Errors.Count == 0).ToList().Count > 0 && researcher != null && work != null)
                {
                    _eventAggregator.PublishEvent(new WorkImportedEvent(
                        researcher,
                        work,
                        allImportedTrackFiles.Where(s => s.VersionId == workVersion.Id).ToList(),
                        allOldTrackFiles.Where(s => s.VersionId == workVersion.Id).ToList(),
                        replaceExisting,
                        downloadClientItem));
                }
            }

            //Adding all the rejected decisions
            importResults.AddRange(decisions.Where(c => !c.Approved)
                                            .Select(d => new ImportResult(d, d.Rejections.Select(r => r.Reason).ToArray())));

            // Refresh any researchers we added
            if (addedResearchers.Any())
            {
                _commandQueueManager.Push(new BulkRefreshResearcherCommand(addedResearchers.Select(x => x.Id).ToList(), true));
            }

            var addedResearcherMetadataIds = addedResearchers.Select(x => x.ResearcherMetadataId).ToHashSet();
            var worksToRefresh = addedWorks.Where(x => !addedResearcherMetadataIds.Contains(x.ResearcherMetadataId)).ToList();

            if (worksToRefresh.Any())
            {
                _logger.Debug("Refreshing info for {0} new works", worksToRefresh.Count);
                _commandQueueManager.Push(new BulkRefreshWorkCommand(worksToRefresh.Select(x => x.Id).ToList()));
            }

            return importResults;
        }

        private Researcher EnsureResearcherAdded(List<ImportDecision<LocalWork>> decisions, List<Researcher> addedResearchers)
        {
            var researcher = decisions.First().Item.Researcher;

            if (researcher.Id == 0)
            {
                var dbResearcher = _researcherService.FindById(researcher.ForeignResearcherId);

                if (dbResearcher == null)
                {
                    _logger.Debug("Adding remote researcher {0}", researcher);

                    var path = decisions.First().Item.Path;
                    var rootFolder = _rootFolderService.GetBestRootFolder(path);

                    researcher.RootFolderPath = rootFolder.Path;
                    researcher.MetadataProfileId = rootFolder.DefaultMetadataProfileId;
                    researcher.QualityProfileId = rootFolder.DefaultQualityProfileId;
                    researcher.Monitored = rootFolder.DefaultMonitorOption != MonitorTypes.None;
                    researcher.MonitorNewItems = rootFolder.DefaultNewItemMonitorOption;

                    // Not everything they have published, only the works there are files of
                    researcher.ListWorks = ListWorksTypes.Added;
                    researcher.Tags = rootFolder.DefaultTags;
                    researcher.AddOptions = new AddResearcherOptions
                    {
                        SearchForMissingWorks = false,
                        Monitored = researcher.Monitored,
                        Monitor = rootFolder.DefaultMonitorOption
                    };

                    try
                    {
                        dbResearcher = _addResearcherService.AddResearcher(researcher, false);

                        // this looks redundant but is necessary to get the LazyLoads populated
                        dbResearcher = _researcherService.GetResearcher(dbResearcher.Id);
                        addedResearchers.Add(dbResearcher);
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Failed to add researcher {0}", researcher);
                        foreach (var decision in decisions)
                        {
                            decision.Reject(new Rejection("Failed to add missing researcher", RejectionType.Temporary));
                        }

                        return null;
                    }
                }

                // Put in the newly loaded researcher
                foreach (var decision in decisions)
                {
                    decision.Item.Researcher = dbResearcher;
                    decision.Item.Work.Researcher = dbResearcher;
                    decision.Item.Work.ResearcherMetadataId = dbResearcher.ResearcherMetadataId;
                }

                researcher = dbResearcher;
            }

            return researcher;
        }

        private Work EnsureWorkAdded(List<ImportDecision<LocalWork>> decisions, List<Work> addedWorks)
        {
            var work = decisions.First().Item.Work;

            if (work.Id == 0)
            {
                var dbWork = _workService.FindById(work.ForeignWorkId);

                if (dbWork == null)
                {
                    _logger.Debug("Adding remote work {0}", work);

                    if (work.ResearcherMetadataId == 0)
                    {
                        throw new InvalidOperationException("Cannot insert work with ResearcherMetadataId = 0");
                    }

                    try
                    {
                        work.Monitored = work.Researcher.Value.Monitored;
                        work.Added = DateTime.UtcNow;
                        _workService.InsertMany(new List<Work> { work });
                        addedWorks.Add(work);

                        work.Versions.Value.ForEach(x => x.WorkId = work.Id);
                        _workVersionService.InsertMany(work.Versions.Value);

                        dbWork = _workService.FindById(work.ForeignWorkId);
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Failed to add work {0}", work);
                        RejectWork(decisions);

                        return null;
                    }
                }

                var workVersion = dbWork.Versions.Value.ExclusiveOrDefault(x => x.ForeignVersionId == decisions.First().Item.WorkVersion.ForeignVersionId);
                if (workVersion == null)
                {
                    RejectWork(decisions);
                    return null;
                }

                // Populate the new DB work
                foreach (var decision in decisions)
                {
                    decision.Item.Work = dbWork;
                    decision.Item.WorkVersion = workVersion;
                }

                work = dbWork;
            }

            return work;
        }

        private WorkVersion EnsureWorkVersionAdded(List<ImportDecision<LocalWork>> decisions)
        {
            var work = decisions.First().Item.Work;
            var workVersion = decisions.First().Item.WorkVersion;

            if (workVersion.Id == 0)
            {
                var dbWorkVersion = _workVersionService.GetWorkVersionByForeignWorkVersionId(workVersion.ForeignVersionId);

                if (dbWorkVersion == null)
                {
                    _logger.Debug("Adding remote version {0}", workVersion);

                    try
                    {
                        workVersion.WorkId = work.Id;
                        workVersion.Monitored = false;
                        _workVersionService.InsertMany(new List<WorkVersion> { workVersion });

                        dbWorkVersion = _workVersionService.GetWorkVersionByForeignWorkVersionId(workVersion.ForeignVersionId);
                    }
                    catch (Exception e)
                    {
                        _logger.Error(e, "Failed to add version {0}", workVersion);
                        RejectWork(decisions);

                        return null;
                    }

                    // Populate the new DB work
                    foreach (var decision in decisions)
                    {
                        decision.Item.WorkVersion = dbWorkVersion;
                    }

                    workVersion = dbWorkVersion;
                }
            }

            return workVersion;
        }

        private void RejectWork(List<ImportDecision<LocalWork>> decisions)
        {
            foreach (var decision in decisions)
            {
                decision.Reject(new Rejection("Failed to add missing work", RejectionType.Temporary));
            }
        }

        private void RemoveExistingTrackFiles(Researcher researcher, Work work)
        {
            var rootFolder = _diskProvider.GetParentFolder(researcher.Path);
            var previousFiles = _mediaFileService.GetFilesByWork(work.Id);

            _logger.Debug("Deleting {0} existing files for {1}", previousFiles.Count, work);

            foreach (var previousFile in previousFiles)
            {
                var subfolder = rootFolder.GetRelativePath(_diskProvider.GetParentFolder(previousFile.Path));
                if (_diskProvider.FileExists(previousFile.Path))
                {
                    _logger.Debug("Removing existing work file: {0}", previousFile);
                    _recycleBinProvider.DeleteFile(previousFile.Path, subfolder);
                }

                _mediaFileService.Delete(previousFile, DeleteMediaFileReason.Upgrade);
            }
        }

        private string GetSceneReleaseName(DownloadClientItem downloadClientItem)
        {
            if (downloadClientItem != null)
            {
                var title = Parser.Parser.RemoveFileExtension(downloadClientItem.Title);

                var parsedTitle = Parser.Parser.ParseWorkTitle(title);

                if (parsedTitle != null)
                {
                    return title;
                }
            }

            return null;
        }
    }
}
