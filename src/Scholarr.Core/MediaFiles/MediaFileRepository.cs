using System.Collections.Generic;
using System.IO;
using System.Linq;
using Scholarr.Common;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MediaFiles
{
    public interface IMediaFileRepository : IBasicRepository<WorkFile>
    {
        List<WorkFile> GetFilesByAuthor(int authorId);
        List<WorkFile> GetLinkedFiles(int authorId);
        List<WorkFile> GetFilesByAuthorMetadataId(int authorMetadataId);
        List<WorkFile> GetFilesByWork(int workId);
        List<WorkFile> GetFilesByEdition(int editionId);
        List<WorkFile> GetUnmappedFiles();
        List<WorkFile> GetFilesWithBasePath(string path);
        List<WorkFile> GetFileWithPath(List<string> paths);
        WorkFile GetFileWithPath(string path);
        void DeleteFilesByWork(int workId);
        void UnlinkFilesByWork(int workId);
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
            .LeftJoin<WorkFile, Edition>((b, e) => b.EditionId == e.Id)
            .LeftJoin<Edition, Work>((e, b) => e.BookId == b.Id)
            .LeftJoin<Work, Author>((work, author) => work.AuthorMetadataId == author.AuthorMetadataId)
            .LeftJoin<Author, AuthorMetadata>((a, m) => a.AuthorMetadataId == m.Id);

        protected override List<WorkFile> Query(SqlBuilder builder) => Query(_database, builder).ToList();

        public static IEnumerable<WorkFile> Query(IDatabase database, SqlBuilder builder)
        {
            return database.QueryJoined<WorkFile, Edition, Work, Author, AuthorMetadata>(builder, (file, edition, work, author, metadata) => Map(file, edition, work, author, metadata));
        }

        private static WorkFile Map(WorkFile file, Edition edition, Work work, Author author, AuthorMetadata metadata)
        {
            file.Edition = edition;

            if (edition != null)
            {
                edition.Work = work;
            }

            if (author != null)
            {
                author.Metadata = metadata;
            }

            file.Author = author;

            return file;
        }

        public List<WorkFile> GetFilesByAuthor(int authorId)
        {
            return Query(Builder().Where<Author>(a => a.Id == authorId));
        }

        public List<WorkFile> GetLinkedFiles(int authorId)
        {
            return Query(Builder().Where(WorkAuthorRepository.LinkedTo(authorId)));
        }

        public List<WorkFile> GetFilesByAuthorMetadataId(int authorMetadataId)
        {
            return Query(Builder().Where<Work>(b => b.AuthorMetadataId == authorMetadataId));
        }

        public List<WorkFile> GetFilesByWork(int workId)
        {
            return Query(Builder().Where<Work>(b => b.Id == workId));
        }

        public List<WorkFile> GetFilesByEdition(int editionId)
        {
            return Query(Builder().Where<WorkFile>(f => f.EditionId == editionId));
        }

        public List<WorkFile> GetUnmappedFiles()
        {
            return _database.Query<WorkFile>(new SqlBuilder(_database.DatabaseType).Select(typeof(WorkFile))
                                              .Where<WorkFile>(t => t.EditionId == 0)).ToList();
        }

        public void DeleteFilesByWork(int workId)
        {
            var fileIds = GetFilesByWork(workId).Select(x => x.Id).ToList();
            Delete(x => fileIds.Contains(x.Id));
        }

        public void UnlinkFilesByWork(int workId)
        {
            var files = GetFilesByWork(workId);
            files.ForEach(x => x.EditionId = 0);
            SetFields(files, f => f.EditionId);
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
                .LeftJoin<WorkFile, Edition>((f, t) => f.EditionId == t.Id);

            var all = _database.QueryJoined<WorkFile, Edition>(builder, (file, work) => MapTrack(file, work)).ToList();

            var joined = all.Join(paths, x => x.Path, x => x, (file, path) => file, PathEqualityComparer.Instance).ToList();
            return joined;
        }

        private WorkFile MapTrack(WorkFile file, Edition work)
        {
            file.Edition = work;
            return file;
        }
    }
}
