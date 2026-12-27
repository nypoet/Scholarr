using System.Collections.Generic;

namespace Scholarr.Core.Books
{
    public interface ICollectionService
    {
        Collection FindById(string foreignCollectionId);
        List<Collection> FindById(List<string> foreignCollectionId);
        List<Collection> GetByResearcherMetadataId(int researcherMetadataId);
        List<Collection> GetByResearcherId(int researcherId);
        void Delete(int collectionId);
        void InsertMany(IList<Collection> collections);
        void UpdateMany(IList<Collection> collections);
    }

    public class CollectionService : ICollectionService
    {
        private readonly ICollectionRepository _collectionRepository;

        public CollectionService(ICollectionRepository collectionRepository)
        {
            _collectionRepository = collectionRepository;
        }

        public Collection FindById(string foreignCollectionId)
        {
            return _collectionRepository.FindById(foreignCollectionId);
        }

        public List<Collection> FindById(List<string> foreignCollectionId)
        {
            return _collectionRepository.FindById(foreignCollectionId);
        }

        public List<Collection> GetByResearcherMetadataId(int researcherMetadataId)
        {
            return _collectionRepository.GetByResearcherMetadataId(researcherMetadataId);
        }

        public List<Collection> GetByResearcherId(int researcherId)
        {
            return _collectionRepository.GetByResearcherId(researcherId);
        }

        public void Delete(int collectionId)
        {
            _collectionRepository.Delete(collectionId);
        }

        public void InsertMany(IList<Collection> collections)
        {
            _collectionRepository.InsertMany(collections);
        }

        public void UpdateMany(IList<Collection> collections)
        {
            _collectionRepository.UpdateMany(collections);
        }
    }
}
