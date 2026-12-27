using System.Collections.Generic;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface ISeriesWorkLinkService
    {
        List<SeriesWorkLink> GetLinksBySeries(int seriesId);
        List<SeriesWorkLink> GetLinksBySeriesAndResearcher(int seriesId, string foreignResearcherId);
        List<SeriesWorkLink> GetLinksByWork(List<int> workIds);
        void InsertMany(List<SeriesWorkLink> model);
        void UpdateMany(List<SeriesWorkLink> model);
        void DeleteMany(List<SeriesWorkLink> model);
    }

    public class SeriesWorkLinkService : ISeriesWorkLinkService,
        IHandle<WorkDeletedEvent>
    {
        private readonly ISeriesWorkLinkRepository _repo;

        public SeriesWorkLinkService(ISeriesWorkLinkRepository repo)
        {
            _repo = repo;
        }

        public List<SeriesWorkLink> GetLinksBySeries(int seriesId)
        {
            return _repo.GetLinksBySeries(seriesId);
        }

        public List<SeriesWorkLink> GetLinksBySeriesAndResearcher(int seriesId, string foreignResearcherId)
        {
            return _repo.GetLinksBySeriesAndResearcher(seriesId, foreignResearcherId);
        }

        public List<SeriesWorkLink> GetLinksByWork(List<int> workIds)
        {
            return _repo.GetLinksByWork(workIds);
        }

        public void InsertMany(List<SeriesWorkLink> model)
        {
            _repo.InsertMany(model);
        }

        public void UpdateMany(List<SeriesWorkLink> model)
        {
            _repo.UpdateMany(model);
        }

        public void DeleteMany(List<SeriesWorkLink> model)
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
