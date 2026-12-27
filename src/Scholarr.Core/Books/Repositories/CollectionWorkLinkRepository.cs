using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface ICollectionWorkLinkRepository : IBasicRepository<CollectionWorkLink>
    {
        List<CollectionWorkLink> GetLinksByCollection(int collectionId);
        List<CollectionWorkLink> GetLinksByCollectionAndResearcher(int collectionId, string foreignResearcherId);
        List<CollectionWorkLink> GetLinksByWork(List<int> workIds);
    }

    public class CollectionWorkLinkRepository : BasicRepository<CollectionWorkLink>, ICollectionWorkLinkRepository
    {
        public CollectionWorkLinkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<CollectionWorkLink> GetLinksByCollection(int collectionId)
        {
            return Query(x => x.CollectionId == collectionId);
        }

        public List<CollectionWorkLink> GetLinksByCollectionAndResearcher(int collectionId, string foreignResearcherId)
        {
            return _database.Query<CollectionWorkLink>(
                Builder()
                    .Join<CollectionWorkLink, Work>((l, b) => l.WorkId == b.Id)
                    .Join<Work, ResearcherMetadata>((b, a) => b.ResearcherMetadataId == a.Id)
                    .Where<CollectionWorkLink>(x => x.CollectionId == collectionId)
                    .Where<ResearcherMetadata>(a => a.ForeignResearcherId == foreignResearcherId))
                .ToList();
        }

        public List<CollectionWorkLink> GetLinksByWork(List<int> workIds)
        {
            return _database.QueryJoined<CollectionWorkLink, Collection>(
                Builder()
                .Join<CollectionWorkLink, Collection>((l, s) => l.CollectionId == s.Id)
                .Where<CollectionWorkLink>(x => workIds.Contains(x.WorkId)),
                (link, collection) =>
                {
                    link.Collection = collection;
                    return link;
                })
                .ToList();
        }
    }
}
