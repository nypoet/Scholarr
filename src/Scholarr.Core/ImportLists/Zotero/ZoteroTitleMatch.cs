using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Notifications.Zotero;

namespace Scholarr.Core.ImportLists.Zotero
{
    // For entries without a DOI or arXiv number (#159)
    public static class ZoteroTitleMatch
    {
        private static readonly Regex NotInWords = new (@"[^\p{L}\p{N}]+", RegexOptions.Compiled);

        // What to search for, or null when the entry lacks a title, a year or an author to compare.
        // Small letters, because OpenAlex reads AND, OR and NOT as commands.
        public static string SearchFor(JObject entry)
        {
            return ZoteroEntry.From(entry).TitleAndYear == null || !LastNames(entry).Any() ? null : Words(entry.Value<string>("title")).Trim();
        }

        // The title, the year and at least one author must match
        public static bool IsSame(JObject entry, WorkResource work)
        {
            var found = new JObject { ["title"] = work.Title, ["date"] = work.PublicationYear?.ToString() };
            var title = ZoteroEntry.From(entry).TitleAndYear;

            if (title == null || title != ZoteroEntry.From(found).TitleAndYear || work.Authorships == null)
            {
                return false;
            }

            var authors = work.Authorships.Select(a => Words(a.Author?.DisplayName)).ToList();

            // "van den Berg" is the end of "Jan van den Berg"
            return LastNames(entry).Any(name => authors.Any(a => a.EndsWith(name)));
        }

        private static string[] LastNames(JObject entry)
        {
            // An organization has one name only
            return (entry["creators"] as JArray ?? new JArray())
                .Select(c => Words(c.Value<string>("lastName") ?? c.Value<string>("name")))
                .Where(n => n.IsNotNullOrWhiteSpace())
                .ToArray();
        }

        // " jan van den berg"
        private static string Words(string text)
        {
            return " " + NotInWords.Replace((text ?? string.Empty).RemoveAccent().ToLowerInvariant(), " ").Trim();
        }
    }
}
