using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public class ImportResearcherDefaults
    {
        public int MetadataProfileId { get; set; }
        public int LanguageProfileId { get; set; }
        public int QualityProfileId { get; set; }
        public bool WorkFolder { get; set; }
        public MonitorTypes Monitored { get; set; }
        public HashSet<int> Tags { get; set; }
    }
}
