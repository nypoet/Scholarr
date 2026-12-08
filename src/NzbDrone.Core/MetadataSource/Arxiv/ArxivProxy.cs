using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.OpenAlex;

namespace NzbDrone.Core.MetadataSource.Arxiv
{
    public interface IArxivProxy
    {
        List<ArxivEntry> GetEntries(IEnumerable<string> ids);
    }

    // The arXiv API (https://info.arxiv.org/help/api/). arXiv allows one request every 3 seconds
    // on one connection, counted across all of a user's machines, so every call goes through the
    // shared limiter and IDs are fetched up to 100 at a time.
    public class ArxivProxy : IArxivProxy
    {
        public const string BaseUrl = "https://export.arxiv.org/api/query";
        public const int MaxIdsPerCall = 100;

        public static readonly ProviderLimits Limits = new ("arXiv", TimeSpan.FromSeconds(3), 1);

        private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
        private static readonly XNamespace ArxivNs = "http://arxiv.org/schemas/atom";

        private static readonly Regex IdRegex = new (@"^(?:https?://arxiv\.org/(?:abs|pdf)/|arxiv:)?([a-z\-]+(?:\.[A-Z]{2})?/\d{7}|\d{4}\.\d{4,5})(?:v(\d+))?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IProviderHttpClient _httpClient;
        private readonly IConfigFileProvider _configFileProvider;

        public ArxivProxy(IProviderHttpClient httpClient, IConfigFileProvider configFileProvider)
        {
            _httpClient = httpClient;
            _configFileProvider = configFileProvider;
        }

        // The latest version of each ID; IDs arXiv does not know are left out
        public List<ArxivEntry> GetEntries(IEnumerable<string> ids)
        {
            var bare = ids.Select(i => ParseId(i).Id).Where(i => i != null).Distinct().ToList();
            var results = new List<ArxivEntry>();

            foreach (var batch in bare.Chunk(MaxIdsPerCall))
            {
                var request = new HttpRequestBuilder(BaseUrl)
                    .SetHeader("User-Agent", OpenAlexProxy.UserAgent(_configFileProvider.MetadataContactEmail))
                    .AddQueryParam("id_list", string.Join(",", batch))
                    .AddQueryParam("max_results", batch.Length)
                    .Build();

                results.AddRange(ParseFeed(_httpClient.Execute(Limits, request).Content));
            }

            return results;
        }

        // "http://arxiv.org/abs/2610.02945v2" -> ("2610.02945", 2); version 0 when there is none
        public static (string Id, int Version) ParseId(string id)
        {
            var match = id == null ? null : IdRegex.Match(id.Trim());

            if (match is not { Success: true })
            {
                return (null, 0);
            }

            return (match.Groups[1].Value, match.Groups[2].Success ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : 0);
        }

        public static List<ArxivEntry> ParseFeed(string xml)
        {
            var feed = XDocument.Parse(xml);

            return feed.Root.Elements(Atom + "entry").Select(ParseEntry).Where(e => e != null).ToList();
        }

        // Errors come back as an entry whose ID is not an arXiv ID; those give null
        private static ArxivEntry ParseEntry(XElement entry)
        {
            var (id, version) = ParseId((string)entry.Element(Atom + "id"));

            if (id == null)
            {
                return null;
            }

            var links = entry.Elements(Atom + "link").ToList();

            return new ArxivEntry
            {
                Id = id,
                Version = version,
                Title = Text(entry.Element(Atom + "title")),
                Summary = Text(entry.Element(Atom + "summary")),
                Published = Date(entry.Element(Atom + "published")),
                Updated = Date(entry.Element(Atom + "updated")),
                Authors = entry.Elements(Atom + "author").Select(a => Text(a.Element(Atom + "name"))).Where(n => n != null).ToList(),
                Categories = entry.Elements(Atom + "category").Select(c => (string)c.Attribute("term")).Where(t => t.IsNotNullOrWhiteSpace()).Distinct().ToList(),
                PrimaryCategory = (string)entry.Element(ArxivNs + "primary_category")?.Attribute("term"),
                Comment = Text(entry.Element(ArxivNs + "comment")),
                Doi = Text(entry.Element(ArxivNs + "doi")),
                AbstractUrl = (string)links.FirstOrDefault(l => (string)l.Attribute("rel") == "alternate")?.Attribute("href"),
                PdfUrl = (string)links.FirstOrDefault(l => (string)l.Attribute("title") == "pdf")?.Attribute("href")
            };
        }

        // Titles and abstracts wrap across lines in the feed
        private static string Text(XElement element)
        {
            var text = element?.Value.CleanSpaces();

            return text.IsNullOrWhiteSpace() ? null : text;
        }

        private static DateTime? Date(XElement element)
        {
            return DateTime.TryParse(element?.Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var date) ? date : null;
        }
    }
}
