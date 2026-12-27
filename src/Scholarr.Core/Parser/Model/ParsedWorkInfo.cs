using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Parser.Model
{
    public class ParsedWorkInfo
    {
        public string BookTitle { get; set; }

        // Set by releases that already know their work (the Open Access indexer, #64), so they
        // are matched by ID instead of by title, also after being held as pending
        public string ForeignBookId { get; set; }
        public string AuthorName { get; set; }
        public ResearcherTitleInfo AuthorTitleInfo { get; set; }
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

            if (BookTitle != null)
            {
                workString = string.Format("{0}", BookTitle);
            }

            return string.Format("{0} - {1} {2}", AuthorName, workString, Quality);
        }
    }
}
