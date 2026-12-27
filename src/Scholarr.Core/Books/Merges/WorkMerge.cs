using System;
using System.Collections.Generic;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    // A preprint that OpenAlex lists as a work of its own, merged into its published paper (#100).
    // The rest is what the preprint was like before, for splitting it off again (#101).
    public class WorkMerge : ModelBase
    {
        public string ForeignWorkId { get; set; }
        public string MergedInto { get; set; }
        public DateTime Merged { get; set; }

        // Split off by the user (#101): the preprint is never merged again
        public bool Split { get; set; }

        public string Title { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public string Citekey { get; set; }
        public string ForeignResearcherId { get; set; }
        public bool Monitored { get; set; }
        public bool MergedIntoMonitored { get; set; }
        public List<int> FileIds { get; set; } = new ();
        public List<int> HistoryIds { get; set; } = new ();
    }
}
