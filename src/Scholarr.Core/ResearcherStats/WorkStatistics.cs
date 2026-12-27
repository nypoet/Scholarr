using Scholarr.Core.Datastore;

namespace Scholarr.Core.ResearcherStats
{
    public class WorkStatistics : ResultSet
    {
        public int AuthorId { get; set; }
        public int BookId { get; set; }

        // Whose folder holds the work's file; another researcher for a shared work (#90)
        public int HomeAuthorId { get; set; }
        public int BookFileCount { get; set; }
        public int BookCount { get; set; }
        public int AvailableBookCount { get; set; }
        public int TotalBookCount { get; set; }
        public long SizeOnDisk { get; set; }
    }
}
