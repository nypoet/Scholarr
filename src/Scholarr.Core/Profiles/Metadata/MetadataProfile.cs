using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Profiles.Metadata
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class MetadataProfile : ModelBase
    {
        public string Name { get; set; }

        // Only marks the empty "None" profile now; OpenAlex has no ratings (#45)
        public double MinPopularity { get; set; }
        public bool SkipMissingDate { get; set; }

        // Readarr's book options, switched off and no longer used (#45); the columns stay
        public bool SkipMissingIsbn { get; set; }
        public bool SkipPartsAndSets { get; set; }

        [JsonPropertyName("skipSeriesSecondary")]
        public bool SkipCollectionSecondary { get; set; }

        // Publication years to add, inclusive; null = no limit. Works without a date are left to
        // SkipMissingDate.
        public int? MinYear { get; set; }
        public int? MaxYear { get; set; }

        // Minimum citation count (0 = off). Works newer than CitationGraceYears are exempt, as new
        // papers start with no citations; skipped works are checked again on each refresh.
        public int MinCitations { get; set; }
        public int CitationGraceYears { get; set; }
        public string AllowedLanguages { get; set; }
        public int MinPages { get; set; }
        public List<string> Ignored { get; set; }

        // Work types to leave out; types not listed (including ones OpenAlex adds later) are kept
        public List<string> SkipWorkTypes { get; set; }

        public MetadataProfile()
        {
            Ignored = new List<string>();
            SkipWorkTypes = new List<string>();
            CitationGraceYears = 2;
        }
    }
}
