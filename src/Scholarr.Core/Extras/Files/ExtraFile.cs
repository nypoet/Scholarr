using System;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Extras.Files
{
    public abstract class ExtraFile : ModelBase
    {
        public int ResearcherId { get; set; }
        public int? WorkFileId { get; set; }
        public int? WorkId { get; set; }
        public string RelativePath { get; set; }
        public DateTime Added { get; set; }
        public DateTime LastUpdated { get; set; }
        public string Extension { get; set; }

        public override string ToString()
        {
            return $"[{Id}] {RelativePath}";
        }
    }
}
