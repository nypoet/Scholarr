using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Parser.Model
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class ParsedWorkInfo
    {
        [JsonPropertyName("bookTitle")]
        public string WorkTitle { get; set; }

        // Set by releases that already know their work (the Open Access indexer, #64), so they
        // are matched by ID instead of by title, also after being held as pending
        [JsonPropertyName("foreignBookId")]
        public string ForeignWorkId { get; set; }

        [JsonPropertyName("authorName")]
        public string ResearcherName { get; set; }

        [JsonPropertyName("authorTitleInfo")]
        public ResearcherTitleInfo ResearcherTitleInfo { get; set; }

        public QualityModel Quality { get; set; }
        public string ReleaseDate { get; set; }
        public bool Discography { get; set; }
        public int DiscographyStart { get; set; }
        public int DiscographyEnd { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public string ReleaseVersion { get; set; }
        public string ReleaseTitle { get; set; }

        [JsonIgnore]
        public Dictionary<string, object> ExtraInfo { get; set; } = new Dictionary<string, object>();

        public override string ToString()
        {
            var workString = "[Unknown Book]";

            if (WorkTitle != null)
            {
                workString = string.Format("{0}", WorkTitle);
            }

            return string.Format("{0} - {1} {2}", ResearcherName, workString, Quality);
        }
    }
}
