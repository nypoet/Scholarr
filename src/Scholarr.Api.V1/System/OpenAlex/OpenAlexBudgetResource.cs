using System;

namespace Scholarr.Api.V1.System.OpenAlex
{
    // Today's OpenAlex budget for System > Status (#83); dollar figures are null until known
    public class OpenAlexBudgetResource
    {
        public bool HasKey { get; set; }
        public decimal? FreeRemainingUsd { get; set; }
        public decimal? FreeLimitUsd { get; set; }
        public DateTime? ResetsAt { get; set; }
        public decimal? PrepaidRemainingUsd { get; set; }
        public decimal PrepaidSpentTodayUsd { get; set; }
        public decimal PrepaidCapUsd { get; set; }
        public int CachedPdfsToday { get; set; }
        public bool CachedPdfsStopped { get; set; }
        public bool MetadataPaused { get; set; }
    }
}
