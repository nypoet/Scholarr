using System.Collections.Generic;
using System.Linq;
using Dapper;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface IResearcherRepository : IBasicRepository<Researcher>
    {
        bool ResearcherPathExists(string path);
        Researcher FindByName(string cleanName);
        Researcher FindById(string foreignResearcherId);
        Dictionary<int, string> AllResearcherPaths();
        Dictionary<int, List<int>> AllResearcherTags();
        Researcher GetResearcherByMetadataId(int researcherMetadataId);
        List<Researcher> GetResearchersByMetadataId(IEnumerable<int> researcherMetadataId);
    }

    public class ResearcherRepository : BasicRepository<Researcher>, IResearcherRepository
    {
        public ResearcherRepository(IMainDatabase database,
                                IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        protected override SqlBuilder Builder() => new SqlBuilder(_database.DatabaseType)
            .Join<Researcher, ResearcherMetadata>((a, m) => a.ResearcherMetadataId == m.Id);

        protected override List<Researcher> Query(SqlBuilder builder) => Query(_database, builder).ToList();

        public static IEnumerable<Researcher> Query(IDatabase database, SqlBuilder builder)
        {
            return database.QueryJoined<Researcher, ResearcherMetadata>(builder, (researcher, metadata) =>
                    {
                        researcher.Metadata = metadata;
                        return researcher;
                    });
        }

        public bool ResearcherPathExists(string path)
        {
            return Query(c => c.Path == path).Any();
        }

        public Researcher FindById(string foreignResearcherId)
        {
            return Query(Builder().Where<ResearcherMetadata>(m => m.ForeignResearcherId == foreignResearcherId)).SingleOrDefault();
        }

        public Researcher FindByName(string cleanName)
        {
            cleanName = cleanName.ToLowerInvariant();

            return Query(s => s.CleanName == cleanName).ExclusiveOrDefault();
        }

        public Dictionary<int, string> AllResearcherPaths()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS \"Key\", \"Path\" AS \"Value\" FROM \"Researchers\"";
                return conn.Query<KeyValuePair<int, string>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Dictionary<int, List<int>> AllResearcherTags()
        {
            using (var conn = _database.OpenConnection())
            {
                var strSql = "SELECT \"Id\" AS \"Key\", \"Tags\" AS \"Value\" FROM \"Researchers\" WHERE \"Tags\" IS NOT NULL";
                return conn.Query<KeyValuePair<int, List<int>>>(strSql).ToDictionary(x => x.Key, x => x.Value);
            }
        }

        public Researcher GetResearcherByMetadataId(int researcherMetadataId)
        {
            return Query(s => s.ResearcherMetadataId == researcherMetadataId).SingleOrDefault();
        }

        public List<Researcher> GetResearchersByMetadataId(IEnumerable<int> researcherMetadataIds)
        {
            return Query(s => researcherMetadataIds.Contains(s.ResearcherMetadataId));
        }
    }
}
