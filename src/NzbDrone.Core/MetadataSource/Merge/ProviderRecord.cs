using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.MetadataSource.Merge
{
    // What one provider said about one work, keyed by the identifier that provider uses (a bare DOI
    // for Crossref). Found is false when the provider did not know the work.
    public class ProviderRecord : ModelBase
    {
        public string Provider { get; set; }
        public string Identifier { get; set; }
        public bool Found { get; set; }
        public DateTime Checked { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string WorkType { get; set; }
        public string Overview { get; set; }
        public string Publisher { get; set; }
        public int PageCount { get; set; }

        // The author's comment, from arXiv
        public string Comment { get; set; }
    }
}
