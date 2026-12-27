using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.EnsureThat;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface IEditionRepository : IBasicRepository<Edition>
    {
        List<Edition> GetAllMonitoredEditions();
        Edition FindByForeignEditionId(string foreignEditionId);
        List<Edition> FindByWork(IEnumerable<int> ids);
        List<Edition> FindByResearcher(int id);
        List<Edition> FindByResearcherMetadataId(int id, bool onlyMonitored);
        Edition FindByTitle(int researcherMetadataId, string title);
        List<Edition> GetEditionsForRefresh(int workId, List<string> foreignEditionIds);
        List<Edition> SetMonitored(Edition edition);
    }

    public class EditionRepository : BasicRepository<Edition>, IEditionRepository
    {
        public EditionRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<Edition> GetAllMonitoredEditions()
        {
            return Query(x => x.Monitored == true);
        }

        public Edition FindByForeignEditionId(string foreignEditionId)
        {
            var edition = Query(x => x.ForeignEditionId == foreignEditionId).SingleOrDefault();

            return edition;
        }

        public List<Edition> GetEditionsForRefresh(int workId, List<string> foreignEditionIds)
        {
            return Query(r => r.BookId == workId || foreignEditionIds.Contains(r.ForeignEditionId));
        }

        public List<Edition> FindByWork(IEnumerable<int> ids)
        {
            // populate the works and researcher metadata also
            // this hopefully speeds up the track matching a lot
            var builder = new SqlBuilder(_database.DatabaseType)
                .LeftJoin<Edition, Work>((e, b) => e.BookId == b.Id)
                .LeftJoin<Work, ResearcherMetadata>((b, a) => b.AuthorMetadataId == a.Id)
                .Where<Edition>(r => ids.Contains(r.BookId));

            return _database.QueryJoined<Edition, Work, ResearcherMetadata>(builder, (edition, work, metadata) =>
                    {
                        if (work != null)
                        {
                            work.AuthorMetadata = metadata;
                            edition.Work = work;
                        }

                        return edition;
                    }).ToList();
        }

        public List<Edition> FindByResearcher(int id)
        {
            return Query(Builder().Join<Edition, Work>((e, b) => e.BookId == b.Id)
                         .Join<Work, Researcher>((b, a) => b.AuthorMetadataId == a.AuthorMetadataId)
                         .Where<Researcher>(a => a.Id == id));
        }

        public List<Edition> FindByResearcherMetadataId(int researcherMetadataId, bool onlyMonitored)
        {
            var builder = Builder().Join<Edition, Work>((e, b) => e.BookId == b.Id)
                .Where<Work>(b => b.AuthorMetadataId == researcherMetadataId);

            if (onlyMonitored)
            {
                builder = builder.OrWhere<Edition>(e => e.Monitored == true);
                builder = builder.OrWhere<Work>(b => b.AnyEditionOk == true);
            }

            return Query(builder);
        }

        public Edition FindByTitle(int researcherMetadataId, string title)
        {
            return Query(Builder().Join<Edition, Work>((e, b) => e.BookId == b.Id)
                .Where<Work>(b => b.AuthorMetadataId == researcherMetadataId)
                .Where<Edition>(e => e.Monitored == true)
                .Where<Edition>(e => e.Title == title))
                .FirstOrDefault();
        }

        public List<Edition> SetMonitored(Edition edition)
        {
            var allEditions = FindByWork(new[] { edition.BookId });
            allEditions.ForEach(r => r.Monitored = r.Id == edition.Id);
            Ensure.That(allEditions.Count(x => x.Monitored) == 1).IsTrue();
            UpdateMany(allEditions);
            return allEditions;
        }
    }
}
