using System.Collections.Generic;

namespace Scholarr.Core.MediaFiles
{
    public class RenameWorkFilePreview
    {
        public int ResearcherId { get; set; }
        public int WorkId { get; set; }
        public List<int> TrackNumbers { get; set; }
        public int WorkFileId { get; set; }
        public string ExistingPath { get; set; }
        public string NewPath { get; set; }
    }
}
