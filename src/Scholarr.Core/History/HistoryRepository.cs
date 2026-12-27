using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.History
{
    public interface IHistoryRepository : IBasicRepository<EntityHistory>
    {
        EntityHistory MostRecentForWork(int workId);
        EntityHistory MostRecentForDownloadId(string downloadId);
        List<EntityHistory> FindByDownloadId(string downloadId);
        List<EntityHistory> GetByResearcher(int researcherId, EntityHistoryEventType? eventType);
        List<EntityHistory> GetByWork(int workId, EntityHistoryEventType? eventType);
        List<EntityHistory> FindDownloadHistory(int idResearcherId, QualityModel quality);
        void DeleteForResearcher(int researcherId);
        List<EntityHistory> Since(DateTime date, EntityHistoryEventType? eventType);
    }

    public class HistoryRepository : BasicRepository<EntityHistory>, IHistoryRepository
    {
        public HistoryRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public EntityHistory MostRecentForWork(int workId)
        {
            return Query(h => h.WorkId == workId).MaxBy(h => h.Date);
        }

        public EntityHistory MostRecentForDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId).MaxBy(h => h.Date);
        }

        public List<EntityHistory> FindByDownloadId(string downloadId)
        {
            return _database.QueryJoined<EntityHistory, Researcher, Work>(
                Builder()
                .Join<EntityHistory, Researcher>((h, a) => h.ResearcherId == a.Id)
                .Join<EntityHistory, Work>((h, a) => h.WorkId == a.Id)
                .Where<EntityHistory>(h => h.DownloadId == downloadId),
                (history, researcher, work) =>
                {
                    history.Researcher = researcher;
                    history.Work = work;
                    return history;
                }).ToList();
        }

        public List<EntityHistory> GetByResearcher(int researcherId, EntityHistoryEventType? eventType)
        {
            var builder = Builder().Where<EntityHistory>(h => h.ResearcherId == researcherId);

            if (eventType.HasValue)
            {
                builder.Where<EntityHistory>(h => h.EventType == eventType);
            }

            return Query(builder).OrderByDescending(h => h.Date).ToList();
        }

        public List<EntityHistory> GetByWork(int workId, EntityHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<EntityHistory, Work>((h, a) => h.WorkId == a.Id)
                .Where<EntityHistory>(h => h.WorkId == workId);

            if (eventType.HasValue)
            {
                builder.Where<EntityHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<EntityHistory, Work>(
                builder,
                (history, work) =>
                {
                    history.Work = work;
                    return history;
                }).OrderByDescending(h => h.Date).ToList();
        }

        public List<EntityHistory> FindDownloadHistory(int idResearcherId, QualityModel quality)
        {
            var allowed = new[] { (int)EntityHistoryEventType.Grabbed, (int)EntityHistoryEventType.DownloadFailed, (int)EntityHistoryEventType.BookFileImported };

            return Query(h => h.ResearcherId == idResearcherId &&
                         h.Quality == quality &&
                         allowed.Contains((int)h.EventType));
        }

        public void DeleteForResearcher(int researcherId)
        {
            Delete(c => c.ResearcherId == researcherId);
        }

        protected override SqlBuilder PagedBuilder() => new SqlBuilder(_database.DatabaseType)
            .Join<EntityHistory, Researcher>((h, a) => h.ResearcherId == a.Id)
            .Join<Researcher, ResearcherMetadata>((l, r) => l.ResearcherMetadataId == r.Id)
            .Join<EntityHistory, Work>((h, a) => h.WorkId == a.Id);

        protected override IEnumerable<EntityHistory> PagedQuery(SqlBuilder builder) =>
            _database.QueryJoined<EntityHistory, Researcher, ResearcherMetadata, Work>(builder, (history, researcher, metadata, work) =>
                    {
                        researcher.Metadata = metadata;
                        history.Researcher = researcher;
                        history.Work = work;
                        return history;
                    });

        public List<EntityHistory> Since(DateTime date, EntityHistoryEventType? eventType)
        {
            var builder = Builder()
                .Join<EntityHistory, Researcher>((h, a) => h.ResearcherId == a.Id)
                .LeftJoin<EntityHistory, Work>((h, b) => h.WorkId == b.Id)
                .Where<EntityHistory>(x => x.Date >= date);

            if (eventType.HasValue)
            {
                builder.Where<EntityHistory>(h => h.EventType == eventType);
            }

            return _database.QueryJoined<EntityHistory, Researcher, Work>(builder, (history, researcher, work) =>
            {
                history.Researcher = researcher;
                history.Work = work;
                return history;
            }).OrderBy(h => h.Date).ToList();
        }
    }
}
