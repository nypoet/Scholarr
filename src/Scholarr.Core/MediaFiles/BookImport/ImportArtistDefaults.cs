using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.BookImport
{
    public class ImportAuthorDefaults
    {
        public int MetadataProfileId { get; set; }
        public int LanguageProfileId { get; set; }
        public int QualityProfileId { get; set; }
        public bool BookFolder { get; set; }
        public MonitorTypes Monitored { get; set; }
        public HashSet<int> Tags { get; set; }
    }
}
