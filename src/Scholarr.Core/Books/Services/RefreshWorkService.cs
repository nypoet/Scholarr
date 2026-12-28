using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NLog;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Exceptions;
using Scholarr.Core.History;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.Books
{
    public interface IRefreshWorkService
    {
        bool RefreshWorkInfo(Work work, List<Work> remoteWorks, Researcher remoteData, bool forceUpdateFileTags);
        bool RefreshWorkInfo(List<Work> works, List<Work> remoteWorks, Researcher remoteData, bool forceWorkRefresh, bool forceUpdateFileTags, DateTime? lastUpdate);
    }

    public class RefreshWorkService : RefreshEntityServiceBase<Work, WorkVersion>,
        IRefreshWorkService,
        IExecute<RefreshWorkCommand>,
        IExecute<BulkRefreshWorkCommand>
    {
        private readonly IWorkService _workService;
        private readonly IResearcherService _researcherService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IAddResearcherService _addResearcherService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IProvideResearcherInfo _researcherInfo;
        private readonly IProvideWorkInfo _workInfo;
        private readonly IRefreshWorkVersionService _refreshWorkVersionService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IHistoryService _historyService;
        private readonly IEventAggregator _eventAggregator;
        private readonly ICheckIfWorkShouldBeRefreshed _checkIfWorkShouldBeRefreshed;
        private readonly IMapCoversToLocal _mediaCoverService;
        private readonly Logger _logger;

        public RefreshWorkService(IWorkService workService,
                                  IResearcherService researcherService,
                                  IRootFolderService rootFolderService,
                                  IAddResearcherService addResearcherService,
                                  IWorkVersionService workVersionService,
                                  IResearcherMetadataService researcherMetadataService,
                                  IProvideResearcherInfo researcherInfo,
                                  IProvideWorkInfo workInfo,
                                  IRefreshWorkVersionService refreshWorkVersionService,
                                  IMediaFileService mediaFileService,
                                  IHistoryService historyService,
                                  IEventAggregator eventAggregator,
                                  ICheckIfWorkShouldBeRefreshed checkIfWorkShouldBeRefreshed,
                                  IMapCoversToLocal mediaCoverService,
                                  Logger logger)
        : base(logger, researcherMetadataService)
        {
            _workService = workService;
            _researcherService = researcherService;
            _rootFolderService = rootFolderService;
            _addResearcherService = addResearcherService;
            _workVersionService = workVersionService;
            _researcherInfo = researcherInfo;
            _workInfo = workInfo;
            _refreshWorkVersionService = refreshWorkVersionService;
            _mediaFileService = mediaFileService;
            _historyService = historyService;
            _eventAggregator = eventAggregator;
            _checkIfWorkShouldBeRefreshed = checkIfWorkShouldBeRefreshed;
            _mediaCoverService = mediaCoverService;
            _logger = logger;
        }

        private Researcher GetSkyhookData(Work work)
        {
            try
            {
                var tuple = _workInfo.GetWorkInfo(work.ForeignWorkId);
                var researcher = _researcherInfo.GetResearcherInfo(tuple.Item1);
                var newwork = tuple.Item2;

                newwork.Researcher = researcher;
                newwork.ResearcherMetadata = researcher.Metadata.Value;
                newwork.ResearcherMetadataId = work.ResearcherMetadataId;
                newwork.ResearcherMetadata.Value.Id = work.ResearcherMetadataId;

                researcher.Works = new List<Work> { newwork };
                return researcher;
            }
            catch (WorkNotFoundException)
            {
                _logger.Error($"Could not find work with id {work.ForeignWorkId}");
            }

            return null;
        }

        protected override RemoteData GetRemoteData(Work local, List<Work> remote, Researcher data)
        {
            var result = new RemoteData();

            var work = remote.SingleOrDefault(x => x.ForeignWorkId == local.ForeignWorkId);

            if (work == null && ShouldDelete(local))
            {
                return result;
            }

            if (work == null)
            {
                data = GetSkyhookData(local);
                work = data.Works.Value.SingleOrDefault(x => x.ForeignWorkId == local.ForeignWorkId);
            }

            result.Entity = work;
            if (result.Entity != null)
            {
                result.Entity.Id = local.Id;
            }

            return result;
        }

        protected override void EnsureNewParent(Work local, Work remote)
        {
            // Make sure the appropriate researcher exists (it could be that a work changes parent)
            // The authorMetadata entry will be in the db but make sure a corresponding researcher is too
            // so that the work doesn't just disappear.

            // TODO filter by metadata id before hitting database
            _logger.Trace($"Ensuring parent researcher exists [{remote.ResearcherMetadata.Value.ForeignResearcherId}]");

            var newResearcher = _researcherService.FindById(remote.ResearcherMetadata.Value.ForeignResearcherId);

            if (newResearcher == null)
            {
                var oldResearcher = local.Researcher.Value;
                var addResearcher = new Researcher
                {
                    Metadata = remote.ResearcherMetadata.Value,
                    MetadataProfileId = oldResearcher.MetadataProfileId,
                    QualityProfileId = oldResearcher.QualityProfileId,
                    RootFolderPath = _rootFolderService.GetBestRootFolderPath(oldResearcher.Path),
                    Monitored = oldResearcher.Monitored,
                    Tags = oldResearcher.Tags
                };
                _logger.Debug($"Adding missing parent researcher {addResearcher}");
                _addResearcherService.AddResearcher(addResearcher);
            }
        }

        protected override bool ShouldDelete(Work local)
        {
            // not manually added and has no files
            return local.AddOptions.AddType != WorkAddType.Manual &&
                !_mediaFileService.GetFilesByWork(local.Id).Any();
        }

        protected override void LogProgress(Work local)
        {
            _logger.ProgressInfo("Updating Info for {0}", local.Title);
        }

        protected override bool IsMerge(Work local, Work remote)
        {
            return local.ForeignWorkId != remote.ForeignWorkId;
        }

        protected override UpdateResult UpdateEntity(Work local, Work remote)
        {
            UpdateResult result;

            remote.UseDbFieldsFrom(local);

            if (local.Title != (remote.Title ?? "Unknown") ||
                local.ForeignWorkId != remote.ForeignWorkId ||
                local.ResearcherMetadata.Value.ForeignResearcherId != remote.ResearcherMetadata.Value.ForeignResearcherId)
            {
                result = UpdateResult.UpdateTags;
            }
            else if (!local.Equals(remote))
            {
                result = UpdateResult.Standard;
            }
            else
            {
                result = UpdateResult.None;
            }

            // Force update and fetch covers if images have changed so that we can write them into tags
            // if (remote.Images.Any() && !local.Images.SequenceEqual(remote.Images))
            // {
            //     _mediaCoverService.EnsureBookCovers(remote);
            //     result = UpdateResult.UpdateTags;
            // }
            local.UseMetadataFrom(remote);

            local.ResearcherMetadataId = remote.ResearcherMetadata.Value.Id;
            local.LastInfoSync = DateTime.UtcNow;

            return result;
        }

        protected override UpdateResult MergeEntity(Work local, Work target, Work remote)
        {
            _logger.Warn($"Work {local} was merged with {remote} because the original was a duplicate.");

            // Update work ids for trackfiles
            var files = _mediaFileService.GetFilesByWork(local.Id);
            files.ForEach(x => x.VersionId = target.Versions.Value.Single(e => e.Monitored).Id);
            _mediaFileService.Update(files);

            // Update work ids for history
            var items = _historyService.GetByWork(local.Id, null);
            items.ForEach(x => x.WorkId = target.Id);
            _historyService.UpdateMany(items);

            // Finally delete the old work
            _workService.DeleteMany(new List<Work> { local });

            return UpdateResult.UpdateTags;
        }

        protected override Work GetEntityByForeignId(Work local)
        {
            return _workService.FindById(local.ForeignWorkId);
        }

        protected override void SaveEntity(Work local)
        {
            // Use UpdateMany to avoid firing the work edited event
            _workService.UpdateMany(new List<Work> { local });
        }

        protected override void DeleteEntity(Work local, bool deleteFiles)
        {
            _workService.DeleteWork(local.Id, deleteFiles);
        }

        protected override List<WorkVersion> GetRemoteChildren(Work local, Work remote)
        {
            return remote.Versions.Value.DistinctBy(m => m.ForeignVersionId).ToList();
        }

        protected override List<WorkVersion> GetLocalChildren(Work entity, List<WorkVersion> remoteChildren)
        {
            return _workVersionService.GetWorkVersionsForRefresh(entity.Id, remoteChildren.Select(x => x.ForeignVersionId).ToList());
        }

        protected override Tuple<WorkVersion, List<WorkVersion>> GetMatchingExistingChildren(List<WorkVersion> existingChildren, WorkVersion remote)
        {
            var existingChild = existingChildren.SingleOrDefault(x => x.ForeignVersionId == remote.ForeignVersionId);
            return Tuple.Create(existingChild, new List<WorkVersion>());
        }

        protected override void PrepareNewChild(WorkVersion child, Work entity)
        {
            child.WorkId = entity.Id;
            child.Work = entity;
        }

        protected override void PrepareExistingChild(WorkVersion local, WorkVersion remote, Work entity)
        {
            local.WorkId = entity.Id;
            local.Work = entity;

            remote.UseDbFieldsFrom(local);
        }

        protected override void AddChildren(List<WorkVersion> children)
        {
            // hack - add the chilren in refresh children so we can control monitored status
        }

        private void MonitorSingleWorkVersion(SortedChildren children)
        {
            children.Old.ForEach(x => x.Monitored = false);
            var monitored = children.Future.Where(x => x.Monitored).ToList();

            if (monitored.Count == 1)
            {
                return;
            }

            if (monitored.Count == 0)
            {
                monitored = children.Future;
            }

            if (monitored.Count == 0)
            {
                // there are no future children so nothing to do
                return;
            }

            var toMonitor = monitored.OrderByDescending(x => x.Id > 0 ? _mediaFileService.GetFilesByWorkVersion(x.Id).Count : 0)
                .ThenByDescending(x => x.Ratings.Popularity).First();

            monitored.ForEach(x => x.Monitored = false);
            toMonitor.Monitored = true;

            // force update of anything we've messed with
            var extraToUpdate = children.UpToDate.Where(x => monitored.Contains(x));
            children.UpToDate = children.UpToDate.Except(extraToUpdate).ToList();
            children.Updated.AddRange(extraToUpdate);

            Debug.Assert(!children.Future.Any() || children.Future.Count(x => x.Monitored) == 1, "one version monitored");
        }

        protected override bool RefreshChildren(SortedChildren localChildren, List<WorkVersion> remoteChildren, Researcher remoteData, bool forceChildRefresh, bool forceUpdateFileTags, DateTime? lastUpdate)
        {
            // make sure only one of the releases ends up monitored
            MonitorSingleWorkVersion(localChildren);

            localChildren.All.ForEach(x => _logger.Trace($"release: {x} monitored: {x.Monitored}"));

            _workVersionService.InsertMany(localChildren.Added);

            return _refreshWorkVersionService.RefreshWorkVersionInfo(localChildren.Added, localChildren.Updated, localChildren.Merged, localChildren.Deleted, localChildren.UpToDate, remoteChildren, forceUpdateFileTags);
        }

        protected override void PublishEntityUpdatedEvent(Work entity)
        {
            // Fetch fresh from DB so all lazy loads are available
            _eventAggregator.PublishEvent(new WorkUpdatedEvent(_workService.GetWork(entity.Id)));
        }

        public bool RefreshWorkInfo(List<Work> works, List<Work> remoteWorks, Researcher remoteData, bool forceWorkRefresh, bool forceUpdateFileTags, DateTime? lastUpdate)
        {
            var updated = false;

            foreach (var work in works)
            {
                if (forceWorkRefresh || _checkIfWorkShouldBeRefreshed.ShouldRefresh(work))
                {
                    updated |= RefreshWorkInfo(work, remoteWorks, remoteData, forceUpdateFileTags);
                }
                else
                {
                    _logger.Debug("Skipping refresh of work: {0}", work.Title);
                }
            }

            return updated;
        }

        public bool RefreshWorkInfo(Work work, List<Work> remoteWorks, Researcher remoteData, bool forceUpdateFileTags)
        {
            return RefreshEntityInfo(work, remoteWorks, remoteData, true, forceUpdateFileTags, null);
        }

        public bool RefreshWorkInfo(Work work)
        {
            var data = GetSkyhookData(work);

            return RefreshWorkInfo(work, data.Works, data, false);
        }

        public void Execute(BulkRefreshWorkCommand message)
        {
            var works = _workService.GetWorks(message.WorkIds);

            foreach (var work in works)
            {
                RefreshWorkInfo(work);
            }
        }

        public void Execute(RefreshWorkCommand message)
        {
            if (message.WorkId.HasValue)
            {
                var work = _workService.GetWork(message.WorkId.Value);

                RefreshWorkInfo(work);
            }
        }
    }
}
