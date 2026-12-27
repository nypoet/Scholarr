using System;
using System.Text.Json.Serialization;
using Scholarr.Common.Extensions;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.MediaFiles.WorkImport.Manual
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class ManualImportFile : IEquatable<ManualImportFile>
    {
        public string Path { get; set; }

        [JsonPropertyName("authorId")]
        public int ResearcherId { get; set; }

        [JsonPropertyName("bookId")]
        public int WorkId { get; set; }

        [JsonPropertyName("foreignEditionId")]
        public string ForeignVersionId { get; set; }

        public QualityModel Quality { get; set; }
        public int IndexerFlags { get; set; }
        public string DownloadId { get; set; }
        public bool DisableReleaseSwitching { get; set; }

        public bool Equals(ManualImportFile other)
        {
            if (other == null)
            {
                return false;
            }

            return Path.PathEquals(other.Path);
        }

        public override bool Equals(object obj)
        {
            if (obj == null)
            {
                return false;
            }

            if (obj.GetType() != GetType())
            {
                return false;
            }

            return Path.PathEquals(((ManualImportFile)obj).Path);
        }

        public override int GetHashCode()
        {
            return Path != null ? Path.GetHashCode() : 0;
        }
    }
}
