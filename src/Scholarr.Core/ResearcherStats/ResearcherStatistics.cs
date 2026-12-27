using System.Collections.Generic;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.ResearcherStats
{
    public class ResearcherStatistics : ResultSet
    {
        public int ResearcherId { get; set; }
        public int WorkFileCount { get; set; }
        public int WorkCount { get; set; }
        public int AvailableWorkCount { get; set; }
        public int TotalWorkCount { get; set; }
        public long SizeOnDisk { get; set; }
        public List<WorkStatistics> WorkStatistics { get; set; }
    }
}
