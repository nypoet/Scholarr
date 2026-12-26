using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Books
{
    public interface IWorkMergeRepository : IBasicRepository<WorkMerge>
    {
        // The merges in effect that involve any of these works, on either side
        List<WorkMerge> FindFor(IEnumerable<string> foreignBookIds);

        // Hands the records of files kept next to a work's own over to another work
        void MoveExtraFiles(int fromBookId, int toBookId);
        void MoveExtraFilesOf(IEnumerable<int> bookFileIds, int toBookId);
    }

    public class WorkMergeRepository : BasicRepository<WorkMerge>, IWorkMergeRepository
    {
        public WorkMergeRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkMerge> FindFor(IEnumerable<string> foreignBookIds)
        {
            var ids = foreignBookIds.ToHashSet();

            return All().Where(m => !m.Split && (ids.Contains(m.ForeignBookId) || ids.Contains(m.MergedInto))).ToList();
        }

        public void MoveExtraFiles(int fromBookId, int toBookId)
        {
            MoveExtraFiles("BookId", fromBookId, toBookId);
        }

        public void MoveExtraFilesOf(IEnumerable<int> bookFileIds, int toBookId)
        {
            foreach (var id in bookFileIds)
            {
                MoveExtraFiles("BookFileId", id, toBookId);
            }
        }

        private void MoveExtraFiles(string column, int id, int toBookId)
        {
            using var conn = _database.OpenConnection();

            foreach (var table in new[] { "ExtraFiles", "MetadataFiles" })
            {
                conn.Execute($"UPDATE \"{table}\" SET \"BookId\" = @toBookId WHERE \"{column}\" = @id", new { id, toBookId });
            }
        }
    }
}
