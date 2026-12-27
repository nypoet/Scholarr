using System;
using System.Text.Json.Serialization;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.MediaFiles
{
    public class WorkFile : ModelBase
    {
        // these are model properties
        public string Path { get; set; }
        public long Size { get; set; }
        public DateTime Modified { get; set; }
        public DateTime DateAdded { get; set; }
        public string OriginalFilePath { get; set; }
        public string SceneName { get; set; }
        public string ReleaseGroup { get; set; }
        public QualityModel Quality { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public MediaInfoModel MediaInfo { get; set; }
        public int EditionId { get; set; }
        public int Part { get; set; }

        // These are queried from the database
        [JsonPropertyName("author")] // its name in /api/v1
        public LazyLoaded<Researcher> Researcher { get; set; }
        [JsonPropertyName("edition")] // its name in /api/v1
        public LazyLoaded<WorkVersion> WorkVersion { get; set; }

        // Calculated manually
        public int PartCount { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}] {1}", Id, Path);
        }

        public string GetSceneOrFileName()
        {
            if (SceneName.IsNotNullOrWhiteSpace())
            {
                return SceneName;
            }

            if (Path.IsNotNullOrWhiteSpace())
            {
                return System.IO.Path.GetFileNameWithoutExtension(Path);
            }

            return string.Empty;
        }
    }
}
