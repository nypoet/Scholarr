using System;
using System.Collections.Generic;

namespace NzbDrone.Core.MetadataSource.Arxiv
{
    // One <entry> of an arXiv Atom feed: one version of a preprint
    public class ArxivEntry
    {
        // Without the version: "2610.02945" or "math/0211159"
        public string Id { get; set; }
        public int Version { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }

        // First submission; Updated is this version's date
        public DateTime? Published { get; set; }
        public DateTime? Updated { get; set; }
        public List<string> Authors { get; set; } = new ();
        public List<string> Categories { get; set; } = new ();
        public string PrimaryCategory { get; set; }
        public string Comment { get; set; }
        public string Doi { get; set; }
        public string AbstractUrl { get; set; }
        public string PdfUrl { get; set; }
    }
}
