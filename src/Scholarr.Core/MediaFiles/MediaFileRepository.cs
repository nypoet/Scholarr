using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dapper;
using Scholarr.Common;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MediaFiles
{
    public interface IMediaFileRepository : IBasicRepository<WorkFile>
    {
        List<WorkFile> GetLinkedFiles();
        List<WorkFile> GetFilesByResearcher(int researcherId);
        List<WorkFile> GetLinkedFiles(int researcherId);
        List<WorkFile> GetFilesByResearcherMetadataId(int researcherMetadataId);
        List<WorkFile> GetFilesByWork(int workId);
        List<WorkFile> GetFilesByWorkVersion(int workVersionId);
        List<WorkFile> GetUnmappedFiles();
        List<WorkFile> GetFilesWithBasePath(string path);
        List<WorkFile> GetFileWithPath(List<string> paths);
        WorkFile GetFileWithPath(string path);
        void UnlinkOrphanedFiles();
    }

    public class MediaFileRepository : BasicRepository<WorkFile>, IMediaFileRepository
    {
        public MediaFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        // always join with all the other good stuff
        // needed more often than not so better to load it all now
        protected override SqlBuilder Builder() => new SqlBuilder(_database.DatabaseType)
            .LeftJoin<WorkFile, WorkVersion>((b, e) => b.VersionId == e.Id)
            .LeftJoin<WorkVersion, Work>((e, b) => e.WorkId == b.Id)
            .LeftJoin<Work, Researcher>((work, researcher) => work.ResearcherMetadataId == researcher.ResearcherMetadataId)
            .LeftJoin<Researcher, ResearcherMetadata>((a, m) => a.ResearcherMetadataId == m.Id);

        protected override List<WorkFile> Query(SqlBuilder builder) => Query(_database, builder).ToList();

        public static IEnumerable<WorkFile> Query(IDatabase database, SqlBuilder builder)
        {
            return database.QueryJoined<WorkFile, WorkVersion, Work, Researcher, ResearcherMetadata>(builder, (file, workVersion, work, researcher, metadata) => Map(file, workVersion, work, researcher, metadata));
        }

        private static WorkFile Map(WorkFile file, WorkVersion workVersion, Work work, Researcher researcher, ResearcherMetadata metadata)
        {
            file.WorkVersion = workVersion;

            if (workVersion != null)
            {
                workVersion.Work = work;
            }

            if (researcher != null)
            {
                researcher.Metadata = metadata;
            }

            file.Researcher = researcher;

            return file;
        }

        public List<WorkFile> GetLinkedFiles()
        {
            return Query(Builder().Where<WorkFile>(f => f.VersionId > 0));
        }

        public List<WorkFile> GetFilesByResearcher(int researcherId)
        {
            return Query(Builder().Where<Researcher>(a => a.Id == researcherId));
        }

        public List<WorkFile> GetLinkedFiles(int researcherId)
        {
            return Query(Builder().Where(WorkAuthorRepository.LinkedTo(researcherId)));
        }

        public List<WorkFile> GetFilesByResearcherMetadataId(int researcherMetadataId)
        {
            return Query(Builder().Where<Work>(b => b.ResearcherMetadataId == researcherMetadataId));
        }

        public List<WorkFile> GetFilesByWork(int workId)
        {
            return Query(Builder().Where<Work>(b => b.Id == workId));
        }

        public List<WorkFile> GetFilesByWorkVersion(int workVersionId)
        {
            return Query(Builder().Where<WorkFile>(f => f.VersionId == workVersionId));
        }

        public List<WorkFile> GetUnmappedFiles()
        {
            return _database.Query<WorkFile>(new SqlBuilder(_database.DatabaseType).Select(typeof(WorkFile))
                                              .Where<WorkFile>(t => t.VersionId == 0)).ToList();
        }

        // Files of a deleted work can't be found by the work any more, only by their missing version
        public void UnlinkOrphanedFiles()
        {
            using var conn = _database.OpenConnection();

            conn.Execute("UPDATE \"WorkFiles\" SET \"VersionId\" = 0 WHERE \"VersionId\" <> 0 AND NOT EXISTS (SELECT 1 FROM \"WorkVersions\" WHERE \"WorkVersions\".\"Id\" = \"WorkFiles\".\"VersionId\")");
        }

        public List<WorkFile> GetFilesWithBasePath(string path)
        {
            // ensure path ends with a single trailing path separator to avoid matching partial paths
            var safePath = path.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return _database.Query<WorkFile>(new SqlBuilder(_database.DatabaseType).Where<WorkFile>(x => x.Path.StartsWith(safePath))).ToList();
        }

        public WorkFile GetFileWithPath(string path)
        {
            return Query(x => x.Path == path).SingleOrDefault();
        }

        public List<WorkFile> GetFileWithPath(List<string> paths)
        {
            // use more limited join for speed
            var builder = new SqlBuilder(_database.DatabaseType)
                .LeftJoin<WorkFile, WorkVersion>((f, t) => f.VersionId == t.Id);

            var all = _database.QueryJoined<WorkFile, WorkVersion>(builder, (file, work) => MapTrack(file, work)).ToList();

            var joined = all.Join(paths, x => x.Path, x => x, (file, path) => file, PathEqualityComparer.Instance).ToList();
            return joined;
        }

        private WorkFile MapTrack(WorkFile file, WorkVersion work)
        {
            file.WorkVersion = work;
            return file;
        }
    }
}
