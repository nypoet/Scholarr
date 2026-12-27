using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.ResearcherStats;

namespace Scholarr.Api.V1.Author
{
    public class AuthorStatisticsResource
    {
        public int BookFileCount { get; set; }
        public int BookCount { get; set; }
        public int AvailableBookCount { get; set; }
        public int TotalBookCount { get; set; }
        public long SizeOnDisk { get; set; }

        // The works in these numbers whose home is another researcher, so totals can count them once
        public List<SharedBookResource> SharedBooks { get; set; }

        public decimal PercentOfBooks
        {
            get
            {
                if (BookCount == 0)
                {
                    return 0;
                }

                return AvailableBookCount / (decimal)BookCount * 100;
            }
        }
    }

    public class SharedBookResource
    {
        public int BookId { get; set; }
        public int HomeAuthorId { get; set; }
        public int BookCount { get; set; }
        public int BookFileCount { get; set; }
        public long SizeOnDisk { get; set; }
    }

    public static class AuthorStatisticsResourceMapper
    {
        public static AuthorStatisticsResource ToResource(this ResearcherStatistics model)
        {
            if (model == null)
            {
                return null;
            }

            return new AuthorStatisticsResource
            {
                BookFileCount = model.WorkFileCount,
                BookCount = model.WorkCount,
                AvailableBookCount = model.AvailableWorkCount,
                TotalBookCount = model.TotalWorkCount,
                SizeOnDisk = model.SizeOnDisk,
                SharedBooks = (model.WorkStatistics ?? new List<WorkStatistics>())
                    .Where(b => b.HomeResearcherId != model.ResearcherId)
                    .Select(b => new SharedBookResource
                    {
                        BookId = b.WorkId,
                        HomeAuthorId = b.HomeResearcherId,
                        BookCount = b.WorkCount,
                        BookFileCount = b.WorkFileCount,
                        SizeOnDisk = b.SizeOnDisk
                    })
                    .ToList()
            };
        }
    }
}
