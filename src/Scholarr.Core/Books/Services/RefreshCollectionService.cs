using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    public interface IRefreshCollectionService
    {
        bool RefreshCollectionInfo(int researcherMetadataId, List<Collection> remoteWorks, Researcher remoteData, bool forceWorkRefresh, bool forceUpdateFileTags, DateTime? lastUpdate);
    }

    public class RefreshCollectionService : RefreshEntityServiceBase<Collection, CollectionWorkLink>, IRefreshCollectionService
    {
        private readonly IWorkService _workService;
        private readonly ICollectionService _collectionService;
        private readonly ICollectionWorkLinkService _linkService;
        private readonly IRefreshCollectionWorkLinkService _refreshLinkService;
        private readonly Logger _logger;

        public RefreshCollectionService(IWorkService workService,
                                    ICollectionService collectionService,
                                    ICollectionWorkLinkService linkService,
                                    IRefreshCollectionWorkLinkService refreshLinkService,
                                    IResearcherMetadataService researcherMetadataService,
                                    Logger logger)
        : base(logger, researcherMetadataService)
        {
            _workService = workService;
            _collectionService = collectionService;
            _linkService = linkService;
            _refreshLinkService = refreshLinkService;
            _logger = logger;
        }

        protected override RemoteData GetRemoteData(Collection local, List<Collection> remote, Researcher data)
        {
            return new RemoteData
            {
                Entity = remote.SingleOrDefault(x => x.ForeignCollectionId == local.ForeignCollectionId)
            };
        }

        protected override bool IsMerge(Collection local, Collection remote)
        {
            return local.ForeignCollectionId != remote.ForeignCollectionId;
        }

        protected override UpdateResult UpdateEntity(Collection local, Collection remote)
        {
            if (local.Equals(remote))
            {
                return UpdateResult.None;
            }

            local.UseMetadataFrom(remote);

            return UpdateResult.UpdateTags;
        }

        protected override Collection GetEntityByForeignId(Collection local)
        {
            return _collectionService.FindById(local.ForeignCollectionId);
        }

        protected override void SaveEntity(Collection local)
        {
            // Use UpdateMany to avoid firing the work edited event
            _collectionService.UpdateMany(new List<Collection> { local });
        }

        protected override void DeleteEntity(Collection local, bool deleteFiles)
        {
            _logger.Trace($"Removing links for collection {local} researcher {local.ForeignResearcherId}");
            var children = GetLocalChildren(local, null);
            _linkService.DeleteMany(children);

            if (!_linkService.GetLinksByCollection(local.Id).Any())
            {
                _logger.Trace($"Collection {local} has no links remaining, removing");
                _collectionService.Delete(local.Id);
            }
        }

        protected override List<CollectionWorkLink> GetRemoteChildren(Collection local, Collection remote)
        {
            return remote.LinkItems;
        }

        protected override List<CollectionWorkLink> GetLocalChildren(Collection entity, List<CollectionWorkLink> remoteChildren)
        {
            return _linkService.GetLinksByCollectionAndResearcher(entity.Id, entity.ForeignResearcherId);
        }

        protected override Tuple<CollectionWorkLink, List<CollectionWorkLink>> GetMatchingExistingChildren(List<CollectionWorkLink> existingChildren, CollectionWorkLink remote)
        {
            var existingChild = existingChildren.SingleOrDefault(x => x.WorkId == remote.Work.Value.Id);
            var mergeChildren = new List<CollectionWorkLink>();
            return Tuple.Create(existingChild, mergeChildren);
        }

        protected override void PrepareNewChild(CollectionWorkLink child, Collection entity)
        {
            child.Collection = entity;
            child.CollectionId = entity.Id;
            child.WorkId = child.Work.Value.Id;
        }

        protected override void PrepareExistingChild(CollectionWorkLink local, CollectionWorkLink remote, Collection entity)
        {
            local.Collection = entity;
            local.CollectionId = entity.Id;

            remote.Id = local.Id;
            remote.WorkId = local.WorkId;
            remote.CollectionId = entity.Id;
        }

        protected override void AddChildren(List<CollectionWorkLink> children)
        {
            _linkService.InsertMany(children);
        }

        protected override bool RefreshChildren(SortedChildren localChildren, List<CollectionWorkLink> remoteChildren, Researcher remoteData, bool forceChildRefresh, bool forceUpdateFileTags, DateTime? lastUpdate)
        {
            return _refreshLinkService.RefreshCollectionWorkLinkInfo(localChildren.Added, localChildren.Updated, localChildren.Merged, localChildren.Deleted, localChildren.UpToDate, remoteChildren, forceUpdateFileTags);
        }

        public bool RefreshCollectionInfo(int researcherMetadataId, List<Collection> remoteCollections, Researcher remoteData, bool forceWorkRefresh, bool forceUpdateFileTags, DateTime? lastUpdate)
        {
            var updated = false;

            var existingByResearcher = _collectionService.GetByResearcherMetadataId(researcherMetadataId);
            var existingByCollection = _collectionService.FindById(remoteCollections.Select(x => x.ForeignCollectionId).ToList());
            var existing = existingByResearcher.Concat(existingByCollection).GroupBy(x => x.ForeignCollectionId).Select(x => x.First()).ToList();

            var works = _workService.GetWorksByResearcherMetadataId(researcherMetadataId);
            var workDict = works.ToDictionary(x => x.ForeignWorkId);
            var links = new List<CollectionWorkLink>();

            foreach (var s in remoteData.Collections.Value)
            {
                s.LinkItems.Value.ForEach(x => x.Collection = s);
                links.AddRange(s.LinkItems.Value.Where(x => workDict.ContainsKey(x.Work.Value.ForeignWorkId)));
            }

            var grouped = links.GroupBy(x => x.Collection.Value);

            // Put in the links that go with the works we actually have
            foreach (var group in grouped)
            {
                group.Key.LinkItems = group.ToList();
            }

            remoteCollections = grouped.Select(x => x.Key).ToList();

            var toAdd = remoteCollections.ExceptBy(x => x.ForeignCollectionId, existing, x => x.ForeignCollectionId, StringComparer.Ordinal).ToList();
            var all = toAdd.Union(existing).ToList();

            _collectionService.InsertMany(toAdd);

            foreach (var item in all)
            {
                item.ForeignResearcherId = remoteData.ForeignResearcherId;
                updated |= RefreshEntityInfo(item, remoteCollections, remoteData, true, forceUpdateFileTags, null);
            }

            return updated;
        }
    }
}
