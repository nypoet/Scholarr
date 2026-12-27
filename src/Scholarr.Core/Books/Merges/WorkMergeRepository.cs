using System.Collections.Generic;
using System.Linq;
using Dapper;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface IWorkMergeRepository : IBasicRepository<WorkMerge>
    {
        // The merges in effect that involve any of these works, on either side
        List<WorkMerge> FindFor(IEnumerable<string> foreignWorkIds);

        // Hands the records of files kept next to a work's own over to another work
        void MoveExtraFiles(int fromWorkId, int toWorkId);
        void MoveExtraFilesOf(IEnumerable<int> workFileIds, int toWorkId);
    }

    public class WorkMergeRepository : BasicRepository<WorkMerge>, IWorkMergeRepository
    {
        public WorkMergeRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<WorkMerge> FindFor(IEnumerable<string> foreignWorkIds)
        {
            var ids = foreignWorkIds.ToHashSet();

            return All().Where(m => !m.Split && (ids.Contains(m.ForeignWorkId) || ids.Contains(m.MergedInto))).ToList();
        }

        public void MoveExtraFiles(int fromWorkId, int toWorkId)
        {
            MoveExtraFiles("WorkId", fromWorkId, toWorkId);
        }

        public void MoveExtraFilesOf(IEnumerable<int> workFileIds, int toWorkId)
        {
            foreach (var id in workFileIds)
            {
                MoveExtraFiles("WorkFileId", id, toWorkId);
            }
        }

        private void MoveExtraFiles(string column, int id, int toWorkId)
        {
            using var conn = _database.OpenConnection();

            foreach (var table in new[] { "ExtraFiles", "MetadataFiles" })
            {
                conn.Execute($"UPDATE \"{table}\" SET \"WorkId\" = @toWorkId WHERE \"{column}\" = @id", new { id, toWorkId });
            }
        }
    }
}
