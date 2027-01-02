using System;

namespace Scholarr.Core.Update
{
    public class UpdatePackage
    {
        public Version Version { get; set; }
        public DateTime ReleaseDate { get; set; }

        // When the code in it was last changed
        public DateTime SourceDate { get; set; }
        public string FileName { get; set; }
        public string Url { get; set; }
        public UpdateChanges Changes { get; set; }
        public string Hash { get; set; }
        public string Branch { get; set; }
    }
}
