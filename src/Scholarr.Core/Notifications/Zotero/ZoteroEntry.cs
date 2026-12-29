using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Notifications.Zotero
{
    // What tells one paper in a Zotero library from another
    public class ZoteroEntry
    {
        private static readonly Regex DoiPattern = new (@"\b10\.\d{4,9}/[^\s""<>]+", RegexOptions.Compiled);
        private static readonly Regex ArxivPattern = new (@"arxiv(?:\.org)?[:./\s]+(?:abs/|pdf/)?(\d{4}\.\d{4,5}|[a-z-]+(?:\.[a-z]{2})?/\d{7})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Year = new (@"\b\d{4}\b", RegexOptions.Compiled);
        private static readonly Regex NotInTitle = new (@"</?(i|b|sub|sup)>|[^\p{L}\p{N}]", RegexOptions.Compiled);

        public string Key { get; private set; }
        public string Doi { get; private set; }
        public string ArxivId { get; private set; }

        // Letters and digits of the title, then the year
        public string TitleAndYear { get; private set; }

        public static ZoteroEntry From(JObject data)
        {
            string Text(string name) => data.Value<string>(name) ?? string.Empty;

            var title = NotInTitle.Replace(Text("title"), string.Empty).ToLowerInvariant();
            var year = Year.Match(Text("date")).Value;

            // Older entries keep a DOI under Extra, or only in the address
            var doi = DoiPattern.Match(string.Join("\n", Text("DOI"), Text("extra"), Text("url"))).Value.ToLowerInvariant();
            var arxiv = ArxivPattern.Match(string.Join("\n", Text("archiveID"), Text("extra"), Text("DOI"), Text("url")));

            return new ZoteroEntry
            {
                Key = Text("key"),
                Doi = doi.IsNullOrWhiteSpace() || doi.StartsWith("10.48550/arxiv.") ? null : doi,
                ArxivId = arxiv.Success ? arxiv.Groups[1].Value.ToLowerInvariant() : null,
                TitleAndYear = title.Length == 0 || year.Length == 0 ? null : title + year
            };
        }

        public bool HasId => Doi != null || ArxivId != null;

        // The title only counts when one of the two has no ID that could tell them apart
        public bool IsSamePaper(ZoteroEntry other)
        {
            return (Doi != null && Doi == other.Doi) ||
                (ArxivId != null && ArxivId == other.ArxivId) ||
                ((!HasId || !other.HasId) && TitleAndYear != null && TitleAndYear == other.TitleAndYear);
        }
    }
}
