using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Citations;

namespace Scholarr.Core.Notifications.Zotero
{
    // A paper as a Zotero item. The names are Zotero's: https://api.zotero.org/items/new?itemType=journalArticle
    public static class ZoteroMapper
    {
        // Zotero's type, and its names for where the paper was published and who published it
        private static readonly Dictionary<string, (string Type, string Container, string Publisher)> Types = new ()
        {
            { "article-journal", ("journalArticle", "publicationTitle", "publisher") },
            { "review", ("journalArticle", "publicationTitle", "publisher") },
            { "review-book", ("journalArticle", "publicationTitle", "publisher") },
            { "paper-conference", ("conferencePaper", "proceedingsTitle", "publisher") },
            { "article", ("preprint", null, "repository") },
            { "book", ("book", null, "publisher") },
            { "chapter", ("bookSection", "bookTitle", "publisher") },
            { "thesis", ("thesis", null, "university") },
            { "report", ("report", null, "institution") },
            { "dataset", ("dataset", null, "repository") }
        };

        private static readonly HashSet<string> WithPages = new () { "journalArticle", "conferencePaper", "bookSection", "report" };
        private static readonly HashSet<string> WithIssue = new () { "journalArticle", "conferencePaper" };
        private static readonly HashSet<string> WithVolume = new () { "journalArticle", "conferencePaper", "book", "bookSection" };

        public static JObject From(CslItem item, string paperAbstract)
        {
            var (type, container, publisher) = Types.GetValueOrDefault(item.Type ?? string.Empty, ("document", null, "publisher"));
            var result = new JObject { ["itemType"] = type };

            void Set(string name, string value)
            {
                if (name != null && value.IsNotNullOrWhiteSpace())
                {
                    result[name] = value;
                }
            }

            Set("title", item.Title);
            Set("abstractNote", paperAbstract);
            Set(container ?? publisher, item.ContainerTitle);
            Set(publisher, item.Publisher);
            Set("volume", WithVolume.Contains(type) ? item.Volume : null);
            Set("issue", WithIssue.Contains(type) ? item.Issue : null);
            Set("pages", WithPages.Contains(type) ? item.Page : null);
            Set("date", item.Issued == null ? null : string.Join("-", item.Issued.DateParts[0].Select(p => p.ToString("00", CultureInfo.InvariantCulture))));
            Set("DOI", item.Doi);
            Set("url", item.Url);
            Set("citationKey", item.CitationKey);

            // Only preprints have a field for the arXiv ID
            Set(type == "preprint" ? "archiveID" : "extra", item.Note);

            if (item.Author?.Any() == true)
            {
                result["creators"] = new JArray(item.Author.Select(Creator));
            }

            return result;
        }

        private static JObject Creator(CslName name)
        {
            if (name.Literal != null)
            {
                return new JObject { ["creatorType"] = "author", ["name"] = name.Literal };
            }

            return new JObject
            {
                ["creatorType"] = "author",
                ["firstName"] = string.Join(", ", new[] { name.Given, name.Suffix }.Where(p => p.IsNotNullOrWhiteSpace())),
                ["lastName"] = name.Family ?? string.Empty
            };
        }
    }
}
