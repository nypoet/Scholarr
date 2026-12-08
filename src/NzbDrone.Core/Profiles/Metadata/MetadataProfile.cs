using System.Collections.Generic;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Profiles.Metadata
{
    public class MetadataProfile : ModelBase
    {
        public string Name { get; set; }
        public double MinPopularity { get; set; }
        public bool SkipMissingDate { get; set; }
        public bool SkipMissingIsbn { get; set; }
        public bool SkipPartsAndSets { get; set; }
        public bool SkipSeriesSecondary { get; set; }
        public string AllowedLanguages { get; set; }
        public int MinPages { get; set; }
        public List<string> Ignored { get; set; }

        // Work types to leave out; types not listed (including ones OpenAlex adds later) are kept
        public List<string> SkipWorkTypes { get; set; }

        public MetadataProfile()
        {
            Ignored = new List<string>();
            SkipWorkTypes = new List<string>();
        }
    }
}
