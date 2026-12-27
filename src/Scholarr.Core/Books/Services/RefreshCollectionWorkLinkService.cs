using System;
using System.Collections.Generic;
using System.Linq;
using NLog;

namespace Scholarr.Core.Books
{
    public interface IRefreshCollectionWorkLinkService
    {
        bool RefreshCollectionWorkLinkInfo(List<CollectionWorkLink> add, List<CollectionWorkLink> update, List<Tuple<CollectionWorkLink, CollectionWorkLink>> merge, List<CollectionWorkLink> delete, List<CollectionWorkLink> upToDate, List<CollectionWorkLink> remoteCollectionWorkLinks, bool forceUpdateFileTags);
    }

    public class RefreshCollectionWorkLinkService : IRefreshCollectionWorkLinkService
    {
        private readonly ICollectionWorkLinkService _collectionWorkLinkService;
        private readonly Logger _logger;

        public RefreshCollectionWorkLinkService(ICollectionWorkLinkService trackService,
                                            Logger logger)
        {
            _collectionWorkLinkService = trackService;
            _logger = logger;
        }

        public bool RefreshCollectionWorkLinkInfo(List<CollectionWorkLink> add, List<CollectionWorkLink> update, List<Tuple<CollectionWorkLink, CollectionWorkLink>> merge, List<CollectionWorkLink> delete, List<CollectionWorkLink> upToDate, List<CollectionWorkLink> remoteCollectionWorkLinks, bool forceUpdateFileTags)
        {
            var updateList = new List<CollectionWorkLink>();

            foreach (var link in update)
            {
                var remoteCollectionWorkLink = remoteCollectionWorkLinks.Single(e => e.Work.Value.Id == link.WorkId);
                link.UseMetadataFrom(remoteCollectionWorkLink);

                // make sure title is not null
                updateList.Add(link);
            }

            _collectionWorkLinkService.DeleteMany(delete);
            _collectionWorkLinkService.UpdateMany(updateList);

            return add.Any() || delete.Any() || updateList.Any() || merge.Any();
        }
    }
}
