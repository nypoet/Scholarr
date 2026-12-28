using System.Collections.Generic;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    // Who Add Missing Researchers would add
    public class MissingResearchers
    {
        public List<MissingResearcher> Researchers { get; set; } = new ();

        // Files of works that are in the library already
        public int KnownFiles { get; set; }

        // Files that would stay on Unmapped Files
        public int LeftFiles { get; set; }
    }

    public class MissingResearcher
    {
        public string ForeignResearcherId { get; set; }
        public string Name { get; set; }
        public bool InLibrary { get; set; }
        public int FileCount { get; set; }
        public List<string> Titles { get; set; }
    }
}
