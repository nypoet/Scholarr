using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface ICollectionRepository : IBasicRepository<Collection>
    {
        Collection FindById(string foreignCollectionId);
        List<Collection> FindById(List<string> foreignCollectionId);
        List<Collection> GetByResearcherMetadataId(int researcherMetadataId);
        List<Collection> GetByResearcherId(int researcherId);
    }

    public class CollectionRepository : BasicRepository<Collection>, ICollectionRepository
    {
        public CollectionRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public Collection FindById(string foreignCollectionId)
        {
            return Query(x => x.ForeignCollectionId == foreignCollectionId).SingleOrDefault();
        }

        public List<Collection> FindById(List<string> foreignCollectionId)
        {
            return Query(x => foreignCollectionId.Contains(x.ForeignCollectionId));
        }

        public List<Collection> GetByResearcherMetadataId(int researcherMetadataId)
        {
            return QueryDistinct(Builder().Join<Collection, CollectionWorkLink>((l, r) => l.Id == r.CollectionId)
                                 .Join<CollectionWorkLink, Work>((l, r) => l.WorkId == r.Id)
                                 .Where<Work>(x => x.ResearcherMetadataId == researcherMetadataId));
        }

        public List<Collection> GetByResearcherId(int researcherId)
        {
            return QueryDistinct(Builder().Join<Collection, CollectionWorkLink>((l, r) => l.Id == r.CollectionId)
                                 .Join<CollectionWorkLink, Work>((l, r) => l.WorkId == r.Id)
                                 .Join<Work, Researcher>((l, r) => l.ResearcherMetadataId == r.ResearcherMetadataId)
                                 .Where<Researcher>(x => x.Id == researcherId));
        }
    }
}
