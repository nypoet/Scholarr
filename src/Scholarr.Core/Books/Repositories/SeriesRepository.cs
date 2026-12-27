using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface ISeriesRepository : IBasicRepository<Series>
    {
        Series FindById(string foreignSeriesId);
        List<Series> FindById(List<string> foreignSeriesId);
        List<Series> GetByResearcherMetadataId(int researcherMetadataId);
        List<Series> GetByResearcherId(int researcherId);
    }

    public class SeriesRepository : BasicRepository<Series>, ISeriesRepository
    {
        public SeriesRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public Series FindById(string foreignSeriesId)
        {
            return Query(x => x.ForeignSeriesId == foreignSeriesId).SingleOrDefault();
        }

        public List<Series> FindById(List<string> foreignSeriesId)
        {
            return Query(x => foreignSeriesId.Contains(x.ForeignSeriesId));
        }

        public List<Series> GetByResearcherMetadataId(int researcherMetadataId)
        {
            return QueryDistinct(Builder().Join<Series, SeriesWorkLink>((l, r) => l.Id == r.SeriesId)
                                 .Join<SeriesWorkLink, Work>((l, r) => l.BookId == r.Id)
                                 .Where<Work>(x => x.AuthorMetadataId == researcherMetadataId));
        }

        public List<Series> GetByResearcherId(int researcherId)
        {
            return QueryDistinct(Builder().Join<Series, SeriesWorkLink>((l, r) => l.Id == r.SeriesId)
                                 .Join<SeriesWorkLink, Work>((l, r) => l.BookId == r.Id)
                                 .Join<Work, Researcher>((l, r) => l.AuthorMetadataId == r.AuthorMetadataId)
                                 .Where<Researcher>(x => x.Id == researcherId));
        }
    }
}
