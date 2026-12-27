using Scholarr.Core.Datastore;

namespace Scholarr.Core.ResearcherStats
{
    public class WorkStatistics : ResultSet
    {
        public int ResearcherId { get; set; }
        public int WorkId { get; set; }

        // Whose folder holds the work's file; another researcher for a shared work (#90)
        public int HomeResearcherId { get; set; }
        public int WorkFileCount { get; set; }
        public int WorkCount { get; set; }
        public int AvailableWorkCount { get; set; }
        public int TotalWorkCount { get; set; }
        public long SizeOnDisk { get; set; }
    }
}
