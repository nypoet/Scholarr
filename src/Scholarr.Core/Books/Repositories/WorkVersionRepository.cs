using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.EnsureThat;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface IWorkVersionRepository : IBasicRepository<WorkVersion>
    {
        List<WorkVersion> GetAllMonitoredWorkVersions();
        WorkVersion FindByForeignWorkVersionId(string foreignWorkVersionId);
        List<WorkVersion> FindByWork(IEnumerable<int> ids);
        List<WorkVersion> FindByResearcher(int id);
        List<WorkVersion> FindByResearcherMetadataId(int id, bool onlyMonitored);
        WorkVersion FindByTitle(int researcherMetadataId, string title);
        List<WorkVersion> GetWorkVersionsForRefresh(int workId, List<string> foreignWorkVersionIds);
        List<WorkVersion> SetMonitored(WorkVersion workVersion);
    }

    public class WorkVersionRepository : BasicRepository<WorkVersion>, IWorkVersionRepository
    {
        public WorkVersionRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkVersion> GetAllMonitoredWorkVersions()
        {
            return Query(x => x.Monitored == true);
        }

        public WorkVersion FindByForeignWorkVersionId(string foreignWorkVersionId)
        {
            var workVersion = Query(x => x.ForeignVersionId == foreignWorkVersionId).SingleOrDefault();

            return workVersion;
        }

        public List<WorkVersion> GetWorkVersionsForRefresh(int workId, List<string> foreignWorkVersionIds)
        {
            return Query(r => r.WorkId == workId || foreignWorkVersionIds.Contains(r.ForeignVersionId));
        }

        public List<WorkVersion> FindByWork(IEnumerable<int> ids)
        {
            // populate the works and researcher metadata also
            // this hopefully speeds up the track matching a lot
            var builder = new SqlBuilder(_database.DatabaseType)
                .LeftJoin<WorkVersion, Work>((e, b) => e.WorkId == b.Id)
                .LeftJoin<Work, ResearcherMetadata>((b, a) => b.ResearcherMetadataId == a.Id)
                .Where<WorkVersion>(r => ids.Contains(r.WorkId));

            return _database.QueryJoined<WorkVersion, Work, ResearcherMetadata>(builder, (workVersion, work, metadata) =>
                    {
                        if (work != null)
                        {
                            work.ResearcherMetadata = metadata;
                            workVersion.Work = work;
                        }

                        return workVersion;
                    }).ToList();
        }

        public List<WorkVersion> FindByResearcher(int id)
        {
            return Query(Builder().Join<WorkVersion, Work>((e, b) => e.WorkId == b.Id)
                         .Join<Work, Researcher>((b, a) => b.ResearcherMetadataId == a.ResearcherMetadataId)
                         .Where<Researcher>(a => a.Id == id));
        }

        public List<WorkVersion> FindByResearcherMetadataId(int researcherMetadataId, bool onlyMonitored)
        {
            var builder = Builder().Join<WorkVersion, Work>((e, b) => e.WorkId == b.Id)
                .Where<Work>(b => b.ResearcherMetadataId == researcherMetadataId);

            if (onlyMonitored)
            {
                builder = builder.OrWhere<WorkVersion>(e => e.Monitored == true);
                builder = builder.OrWhere<Work>(b => b.AnyVersionOk == true);
            }

            return Query(builder);
        }

        public WorkVersion FindByTitle(int researcherMetadataId, string title)
        {
            return Query(Builder().Join<WorkVersion, Work>((e, b) => e.WorkId == b.Id)
                .Where<Work>(b => b.ResearcherMetadataId == researcherMetadataId)
                .Where<WorkVersion>(e => e.Monitored == true)
                .Where<WorkVersion>(e => e.Title == title))
                .FirstOrDefault();
        }

        public List<WorkVersion> SetMonitored(WorkVersion workVersion)
        {
            var allWorkVersions = FindByWork(new[] { workVersion.WorkId });
            allWorkVersions.ForEach(r => r.Monitored = r.Id == workVersion.Id);
            Ensure.That(allWorkVersions.Count(x => x.Monitored) == 1).IsTrue();
            UpdateMany(allWorkVersions);
            return allWorkVersions;
        }
    }
}
