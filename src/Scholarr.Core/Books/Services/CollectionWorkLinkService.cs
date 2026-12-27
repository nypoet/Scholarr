using System.Collections.Generic;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface ICollectionWorkLinkService
    {
        List<CollectionWorkLink> GetLinksByCollection(int collectionId);
        List<CollectionWorkLink> GetLinksByCollectionAndResearcher(int collectionId, string foreignResearcherId);
        List<CollectionWorkLink> GetLinksByWork(List<int> workIds);
        void InsertMany(List<CollectionWorkLink> model);
        void UpdateMany(List<CollectionWorkLink> model);
        void DeleteMany(List<CollectionWorkLink> model);
    }

    public class CollectionWorkLinkService : ICollectionWorkLinkService,
        IHandle<WorkDeletedEvent>
    {
        private readonly ICollectionWorkLinkRepository _repo;

        public CollectionWorkLinkService(ICollectionWorkLinkRepository repo)
        {
            _repo = repo;
        }

        public List<CollectionWorkLink> GetLinksByCollection(int collectionId)
        {
            return _repo.GetLinksByCollection(collectionId);
        }

        public List<CollectionWorkLink> GetLinksByCollectionAndResearcher(int collectionId, string foreignResearcherId)
        {
            return _repo.GetLinksByCollectionAndResearcher(collectionId, foreignResearcherId);
        }

        public List<CollectionWorkLink> GetLinksByWork(List<int> workIds)
        {
            return _repo.GetLinksByWork(workIds);
        }

        public void InsertMany(List<CollectionWorkLink> model)
        {
            _repo.InsertMany(model);
        }

        public void UpdateMany(List<CollectionWorkLink> model)
        {
            _repo.UpdateMany(model);
        }

        public void DeleteMany(List<CollectionWorkLink> model)
        {
            _repo.DeleteMany(model);
        }

        public void Handle(WorkDeletedEvent message)
        {
            var links = GetLinksByWork(new List<int> { message.Work.Id });
            DeleteMany(links);
        }
    }
}
