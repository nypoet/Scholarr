using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface ISeriesWorkLinkRepository : IBasicRepository<SeriesWorkLink>
    {
        List<SeriesWorkLink> GetLinksBySeries(int seriesId);
        List<SeriesWorkLink> GetLinksBySeriesAndResearcher(int seriesId, string foreignResearcherId);
        List<SeriesWorkLink> GetLinksByWork(List<int> workIds);
    }

    public class SeriesWorkLinkRepository : BasicRepository<SeriesWorkLink>, ISeriesWorkLinkRepository
    {
        public SeriesWorkLinkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<SeriesWorkLink> GetLinksBySeries(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId);
        }

        public List<SeriesWorkLink> GetLinksBySeriesAndResearcher(int seriesId, string foreignResearcherId)
        {
            return _database.Query<SeriesWorkLink>(
                Builder()
                    .Join<SeriesWorkLink, Work>((l, b) => l.BookId == b.Id)
                    .Join<Work, ResearcherMetadata>((b, a) => b.AuthorMetadataId == a.Id)
                    .Where<SeriesWorkLink>(x => x.SeriesId == seriesId)
                    .Where<ResearcherMetadata>(a => a.ForeignAuthorId == foreignResearcherId))
                .ToList();
        }

        public List<SeriesWorkLink> GetLinksByWork(List<int> workIds)
        {
            return _database.QueryJoined<SeriesWorkLink, Series>(
                Builder()
                .Join<SeriesWorkLink, Series>((l, s) => l.SeriesId == s.Id)
                .Where<SeriesWorkLink>(x => workIds.Contains(x.BookId)),
                (link, series) =>
                {
                    link.Series = series;
                    return link;
                })
                .ToList();
        }
    }
}
