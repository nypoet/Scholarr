using System.Collections.Generic;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.ResearcherStats
{
    public class ResearcherStatistics : ResultSet
    {
        public int AuthorId { get; set; }
        public int BookFileCount { get; set; }
        public int BookCount { get; set; }
        public int AvailableBookCount { get; set; }
        public int TotalBookCount { get; set; }
        public long SizeOnDisk { get; set; }
        public List<WorkStatistics> WorkStatistics { get; set; }
    }
}
