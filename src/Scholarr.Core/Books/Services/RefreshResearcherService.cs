using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Configuration;
using Scholarr.Core.Exceptions;
using Scholarr.Core.History;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.Books
{
    public interface IRefreshResearcherService
    {
    }

    public class RefreshResearcherService : RefreshEntityServiceBase<Researcher, Work>,
        IRefreshResearcherService,
        IExecute<RefreshResearcherCommand>,
        IExecute<BulkRefreshResearcherCommand>
    {
        private readonly IProvideResearcherInfo _researcherInfo;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IMetadataProfileService _metadataProfileService;
        private readonly IRefreshWorkService _refreshWorkService;
        private readonly IRefreshCollectionService _refreshCollectionService;
        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IMediaFileService _mediaFileService;
        private readonly IHistoryService _historyService;
        private readonly IRootFolderService _rootFolderService;
        private readonly ICheckIfResearcherShouldBeRefreshed _checkIfResearcherShouldBeRefreshed;
        private readonly IMonitorNewWorkService _monitorNewWorkService;
        private readonly IConfigService _configService;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly IHandOverSharedWorks _handOverSharedWorks;
        private readonly Logger _logger;

        public RefreshResearcherService(IProvideResearcherInfo researcherInfo,
                                    IResearcherService researcherService,
                                    IResearcherMetadataService researcherMetadataService,
                                    IWorkService workService,
                                    IMetadataProfileService metadataProfileService,
                                    IRefreshWorkService refreshWorkService,
                                    IRefreshCollectionService refreshCollectionService,
                                    IEventAggregator eventAggregator,
                                    IManageCommandQueue commandQueueManager,
                                    IMediaFileService mediaFileService,
                                    IHistoryService historyService,
                                    IRootFolderService rootFolderService,
                                    ICheckIfResearcherShouldBeRefreshed checkIfResearcherShouldBeRefreshed,
                                    IMonitorNewWorkService monitorNewWorkService,
                                    IConfigService configService,
                                    IImportListExclusionService importListExclusionService,
                                    IHandOverSharedWorks handOverSharedWorks,
                                    Logger logger)
        : base(logger, researcherMetadataService)
        {
            _researcherInfo = researcherInfo;
            _researcherService = researcherService;
            _workService = workService;
            _metadataProfileService = metadataProfileService;
            _refreshWorkService = refreshWorkService;
            _refreshCollectionService = refreshCollectionService;
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
            _mediaFileService = mediaFileService;
            _historyService = historyService;
            _rootFolderService = rootFolderService;
            _checkIfResearcherShouldBeRefreshed = checkIfResearcherShouldBeRefreshed;
            _monitorNewWorkService = monitorNewWorkService;
            _configService = configService;
            _importListExclusionService = importListExclusionService;
            _handOverSharedWorks = handOverSharedWorks;
            _logger = logger;
        }

        private Researcher GetSkyhookData(string foreignId)
        {
            try
            {
                return _researcherInfo.GetResearcherInfo(foreignId);
            }
            catch (ResearcherNotFoundException)
            {
                _logger.Error($"Could not find researcher with id {foreignId}");
            }

            return null;
        }

        protected override RemoteData GetRemoteData(Researcher local, List<Researcher> remote, Researcher data)
        {
            var result = new RemoteData();

            if (data != null)
            {
                result.Entity = data;
                result.Metadata = new List<ResearcherMetadata> { data.Metadata.Value };
            }

            return result;
        }

        protected override bool ShouldDelete(Researcher local)
        {
            return !_mediaFileService.GetFilesByResearcher(local.Id).Any();
        }

        protected override void LogProgress(Researcher local)
        {
            _logger.ProgressInfo("Updating Info for {0}", local.Name);
        }

        protected override bool IsMerge(Researcher local, Researcher remote)
        {
            _logger.Trace($"local: {local.ResearcherMetadataId} remote: {remote.Metadata.Value.Id}");
            return local.ResearcherMetadataId != remote.Metadata.Value.Id;
        }

        protected override UpdateResult UpdateEntity(Researcher local, Researcher remote)
        {
            var result = UpdateResult.None;

            if (!local.Metadata.Value.Equals(remote.Metadata.Value))
            {
                result = UpdateResult.UpdateTags;
            }

            local.UseMetadataFrom(remote);
            local.Metadata = remote.Metadata;
            local.Collections = remote.Collections.Value;
            local.LastInfoSync = DateTime.UtcNow;

            try
            {
                local.Path = new DirectoryInfo(local.Path).FullName;
                local.Path = local.Path.GetActualCasing();
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't update researcher path for " + local.Path);
            }

            return result;
        }

        protected override UpdateResult MoveEntity(Researcher local, Researcher remote)
        {
            _logger.Debug($"Updating foreign id for {local} to {remote}");

            // We are moving from one metadata to another (will already have been poplated)
            local.ResearcherMetadataId = remote.Metadata.Value.Id;
            local.Metadata = remote.Metadata.Value;

            // Update list exclusion if one exists
            var importExclusion = _importListExclusionService.FindByForeignId(local.Metadata.Value.ForeignResearcherId);

            if (importExclusion != null)
            {
                importExclusion.ForeignId = remote.Metadata.Value.ForeignResearcherId;
                _importListExclusionService.Update(importExclusion);
            }

            // Do the standard update
            UpdateEntity(local, remote);

            // We know we need to update tags as researcher id has changed
            return UpdateResult.UpdateTags;
        }

        protected override UpdateResult MergeEntity(Researcher local, Researcher target, Researcher remote)
        {
            _logger.Warn($"Researcher {local} was replaced with {remote} because the original was a duplicate.");

            // Update list exclusion if one exists
            var importExclusionLocal = _importListExclusionService.FindByForeignId(local.Metadata.Value.ForeignResearcherId);

            if (importExclusionLocal != null)
            {
                var importExclusionTarget = _importListExclusionService.FindByForeignId(target.Metadata.Value.ForeignResearcherId);
                if (importExclusionTarget == null)
                {
                    importExclusionLocal.ForeignId = remote.Metadata.Value.ForeignResearcherId;
                    _importListExclusionService.Update(importExclusionLocal);
                }
            }

            // move any works over to the new researcher and remove the local researcher
            var works = _workService.GetWorksByResearcher(local.Id);
            works.ForEach(x => x.ResearcherMetadataId = target.ResearcherMetadataId);
            _workService.UpdateMany(works);
            _researcherService.DeleteResearcher(local.Id, false);

            // Update history entries to new id
            var items = _historyService.GetByResearcher(local.Id, null);
            items.ForEach(x => x.ResearcherId = target.Id);
            _historyService.UpdateMany(items);

            // We know we need to update tags as researcher id has changed
            return UpdateResult.UpdateTags;
        }

        protected override Researcher GetEntityByForeignId(Researcher local)
        {
            return _researcherService.FindById(local.ForeignResearcherId);
        }

        protected override void SaveEntity(Researcher local)
        {
            _researcherService.UpdateResearcher(local);
        }

        protected override void DeleteEntity(Researcher local, bool deleteFiles)
        {
            _researcherService.DeleteResearcher(local.Id, deleteFiles);
        }

        protected override List<Work> GetRemoteChildren(Researcher local, Researcher remote)
        {
            // Before the metadata profile leaves works out, and before missing ones are removed
            _handOverSharedWorks.HandOverUncredited(local, remote.Works.Value);

            var filtered = _metadataProfileService.FilterWorks(remote, local.MetadataProfileId);

            var all = filtered.DistinctBy(m => m.ForeignWorkId).ToList();
            var ids = all.Select(x => x.ForeignWorkId).ToList();
            var excluded = _importListExclusionService.FindByForeignId(ids).Select(x => x.ForeignId).ToList();
            return all.Where(x => !excluded.Contains(x.ForeignWorkId)).ToList();
        }

        protected override List<Work> GetLocalChildren(Researcher entity, List<Work> remoteChildren)
        {
            var local = _workService.GetWorksForRefresh(entity.ResearcherMetadataId,
                                                        remoteChildren.Select(x => x.ForeignWorkId).ToList());

            // A work with several authors in the library stays with its home researcher. Without this
            // it would move to whichever co-author was refreshed last. remoteChildren is the list being sorted, so drop it there too.
            var ownedElsewhere = local.Where(b => b.ResearcherMetadataId != entity.ResearcherMetadataId).Select(b => b.ForeignWorkId).ToHashSet();

            if (ownedElsewhere.Any())
            {
                _logger.Debug("{0}: {1} works already belong to another researcher; leaving them there", entity, ownedElsewhere.Count);
                remoteChildren.RemoveAll(b => ownedElsewhere.Contains(b.ForeignWorkId));
            }

            // Keep the works in the library up to date, but bring in no others (#106)
            if (entity.ListWorks == ListWorksTypes.Added)
            {
                var inLibrary = local.Select(b => b.ForeignWorkId).ToHashSet();
                var left = remoteChildren.RemoveAll(b => !inLibrary.Contains(b.ForeignWorkId));

                _logger.Debug("{0}: left out {1} works that were not added to the library", entity, left);
            }

            return local.Where(b => !ownedElsewhere.Contains(b.ForeignWorkId)).ToList();
        }

        protected override Tuple<Work, List<Work>> GetMatchingExistingChildren(List<Work> existingChildren, Work remote)
        {
            var existingChild = existingChildren.SingleOrDefault(x => x.ForeignWorkId == remote.ForeignWorkId);
            var mergeChildren = new List<Work>();
            return Tuple.Create(existingChild, mergeChildren);
        }

        protected override void PrepareNewChild(Work child, Researcher entity)
        {
            child.Researcher = entity;
            child.ResearcherMetadata = entity.Metadata.Value;
            child.ResearcherMetadataId = entity.Metadata.Value.Id;
            child.Added = DateTime.UtcNow;
            child.LastInfoSync = DateTime.MinValue;
            child.Monitored = entity.Monitored;
        }

        protected override void PrepareExistingChild(Work local, Work remote, Researcher entity)
        {
            local.Researcher = entity;
            local.ResearcherMetadata = entity.Metadata.Value;
            local.ResearcherMetadataId = entity.Metadata.Value.Id;

            remote.UseDbFieldsFrom(local);
        }

        protected override void ProcessChildren(Researcher entity, SortedChildren children)
        {
            foreach (var work in children.Added)
            {
                work.Monitored = _monitorNewWorkService.ShouldMonitorNewWork(work, children.UpToDate, entity.MonitorNewItems);
            }

            _monitorNewWorkService.MonitorForCoAuthors(children.Added, entity);
        }

        protected override void AddChildren(List<Work> children)
        {
            _workService.InsertMany(children);
        }

        protected override bool RefreshChildren(SortedChildren localChildren, List<Work> remoteChildren, Researcher remoteData, bool forceChildRefresh, bool forceUpdateFileTags, DateTime? lastUpdate)
        {
            return _refreshWorkService.RefreshWorkInfo(localChildren.All, remoteChildren, remoteData, forceChildRefresh, forceUpdateFileTags, lastUpdate);
        }

        protected override void PublishEntityUpdatedEvent(Researcher entity)
        {
            _eventAggregator.PublishEvent(new ResearcherUpdatedEvent(entity));
        }

        protected override void PublishRefreshCompleteEvent(Researcher entity)
        {
            // little hack - trigger the collection update here
            _refreshCollectionService.RefreshCollectionInfo(entity.ResearcherMetadataId, entity.Collections, entity, false, false, null);
            _eventAggregator.PublishEvent(new ResearcherRefreshCompleteEvent(entity));
        }

        protected override void PublishChildrenUpdatedEvent(Researcher entity, List<Work> newChildren, List<Work> updateChildren, List<Work> deleteChildren)
        {
            _eventAggregator.PublishEvent(new WorkInfoRefreshedEvent(entity, newChildren, updateChildren, deleteChildren));
        }

        private void Rescan(List<int> researcherIds, bool isNew, CommandTrigger trigger, bool infoUpdated)
        {
            var rescanAfterRefresh = _configService.RescanAfterRefresh;
            var shouldRescan = true;

            if (isNew)
            {
                _logger.Trace("Forcing rescan. Reason: New researcher added");
                shouldRescan = true;
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.Never)
            {
                _logger.Trace("Skipping rescan. Reason: never rescan after refresh");
                shouldRescan = false;
            }
            else if (rescanAfterRefresh == RescanAfterRefreshType.AfterManual && trigger != CommandTrigger.Manual)
            {
                _logger.Trace("Skipping rescan. Reason: not after automatic refreshes");
                shouldRescan = false;
            }
            else if (!infoUpdated)
            {
                _logger.Trace("Skipping rescan. Reason: no metadata updated");
                shouldRescan = false;
            }

            if (shouldRescan)
            {
                // some metadata has updated so rescan unmatched
                // (but don't add new researchers to reduce repeated searches against api)
                var folders = _rootFolderService.All().Select(x => x.Path).ToList();

                _commandQueueManager.Push(new RescanFoldersCommand(folders, FilterFilesType.Matched, false, researcherIds));
            }
        }

        private void RefreshSelectedResearchers(List<int> researcherIds, bool isNew, CommandTrigger trigger)
        {
            var updated = false;
            var researchers = _researcherService.GetResearchers(researcherIds);

            foreach (var researcher in researchers)
            {
                try
                {
                    var data = GetSkyhookData(researcher.ForeignResearcherId);
                    updated |= RefreshEntityInfo(researcher, null, data, true, false, null);
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't refresh info for {0}", researcher);
                }
            }

            Rescan(researcherIds, isNew, trigger, updated);
        }

        public void Execute(BulkRefreshResearcherCommand message)
        {
            RefreshSelectedResearchers(message.ResearcherIds, message.AreNewResearchers, message.Trigger);
        }

        public void Execute(RefreshResearcherCommand message)
        {
            var trigger = message.Trigger;
            var isNew = message.IsNewResearcher;

            if (message.ResearcherId.HasValue)
            {
                RefreshSelectedResearchers(new List<int> { message.ResearcherId.Value }, isNew, trigger);
            }
            else
            {
                var updated = false;
                var researchers = _researcherService.GetAllResearchers().OrderBy(c => c.Name).ToList();
                var researcherIds = researchers.Select(x => x.Id).ToList();

                var changedResearchers = new HashSet<string>();

                if (message.LastExecutionTime.HasValue && message.LastExecutionTime.Value.AddDays(14) > DateTime.UtcNow)
                {
                    changedResearchers = _researcherInfo.GetChangedResearchers(message.LastStartTime.Value);
                }

                foreach (var researcher in researchers)
                {
                    var manualTrigger = message.Trigger == CommandTrigger.Manual;

                    if ((changedResearchers == null && _checkIfResearcherShouldBeRefreshed.ShouldRefresh(researcher)) ||
                        (changedResearchers != null && changedResearchers.Contains(researcher.ForeignResearcherId)) ||
                        manualTrigger)
                    {
                        try
                        {
                            LogProgress(researcher);
                            var data = GetSkyhookData(researcher.ForeignResearcherId);
                            updated |= RefreshEntityInfo(researcher, null, data, manualTrigger, false, message.LastStartTime);
                        }
                        catch (Exception e)
                        {
                            _logger.Error(e, "Couldn't refresh info for {0}", researcher);
                        }
                    }
                    else
                    {
                        _logger.Info("Skipping refresh of researcher: {0}", researcher.Name);
                    }
                }

                Rescan(researcherIds, isNew, trigger, updated);
            }
        }
    }
}
