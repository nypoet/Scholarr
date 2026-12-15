using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Core.MetadataSource;

namespace NzbDrone.Core.Download.Clients.Direct
{
    // What Direct needs to find an MDPI copy on MDPI's file server: the work's DOI and the journal
    public class MdpiSource
    {
        public string Doi { get; set; }
        public string Journal { get; set; }
    }

    // www.mdpi.com refuses Scholarr's downloads (an anti-bot wall), but MDPI's file server serves the
    // same CC BY PDFs (#77). Its layout is undocumented:
    //   https://mdpi-res.com/d_attachment/{name}/{name}-{VV}-{NNNNN}/article_deploy/{name}-{VV}-{NNNNN}.pdf
    // where {name} is the journal's web name ("sensors", "futureinternet"), which is neither its DOI
    // code ("s", "fi") nor always its title. Direct guesses: a short list of known names, then the
    // title with spaces removed, then the DOI code ("jsan"); a 404 moves on to the next guess.
    public static class MdpiFileServer
    {
        public const string Host = "mdpi-res.com";

        // MDPI journals have at most 24 issues a year
        private const int MaxIssue = 24;

        // MDPI asks for 2 seconds between requests
        public static readonly ProviderLimits Limits = new ("MDPI", TimeSpan.FromSeconds(2));

        // Journals whose web name is neither the title nor the DOI code, by either of those
        private static readonly Dictionary<string, string> KnownNames = new ()
        {
            ["app"] = "applsci",
            ["appliedsciences"] = "applsci"
        };

        // 10.3390/{code}{volume}{II}{article}: the volume is unpadded, the issue two digits and the
        // article four or five, e.g. 10.3390/jsan8030042 is volume 8, issue 3, article 42
        private static readonly Regex DoiRegex = new (@"^(?:https?://(?:dx\.)?doi\.org/)?10\.3390/([a-z]+)(\d{7,10})/?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // https://www.mdpi.com/{issn}/{volume}/{issue}/{article}/pdf
        private static readonly Regex LinkRegex = new (@"^https?://(?:www\.)?mdpi\.com/\d{4}-\d{3}[\dX]/(\d+)/\d+/(\d+)(?:/pdf)?/?(?:[?#].*)?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // The file server links to try for a copy, best guess first; empty when the copy isn't MDPI's
        public static List<string> Candidates(string url, MdpiSource source)
        {
            var urlDoi = Parse(DoiRegex, url);
            var link = urlDoi == null ? Parse(LinkRegex, url) : null;
            var numbers = new List<(int Volume, int Article)>();
            string code = null;

            if (urlDoi != null)
            {
                code = urlDoi[1].ToLowerInvariant();
                numbers.AddRange(Split(urlDoi[2]));
            }
            else if (link != null)
            {
                var number = (int.Parse(link[1]), int.Parse(link[2]));
                numbers.Add(number);

                // The work's DOI gives the code only when it is this article's
                var doi = Parse(DoiRegex, source?.Doi);

                if (doi != null && Split(doi[2]).Contains(number))
                {
                    code = doi[1].ToLowerInvariant();
                }
            }

            var title = source?.Journal == null ? null : new string(source.Journal.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

            var names = new[] { Known(code), Known(title), title, code }
                .Where(n => !string.IsNullOrEmpty(n) && n.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9'))
                .Distinct()
                .ToList();

            return numbers
                .SelectMany(n => names.Select(name => (Name: name, File: $"{n.Volume:D2}-{n.Article:D5}")))
                .Select(f => $"https://{Host}/d_attachment/{f.Name}/{f.Name}-{f.File}/article_deploy/{f.Name}-{f.File}.pdf")
                .ToList();
        }

        // Every reading of a DOI's digits as volume, issue and article, shortest article first
        private static IEnumerable<(int Volume, int Article)> Split(string digits)
        {
            for (var articleLength = 4; articleLength <= 5; articleLength++)
            {
                var volumeLength = digits.Length - 2 - articleLength;

                if (volumeLength < 1 || volumeLength > 3 || digits[0] == '0')
                {
                    continue;
                }

                var issue = int.Parse(digits.Substring(volumeLength, 2));

                if (issue >= 1 && issue <= MaxIssue)
                {
                    yield return (int.Parse(digits.Substring(0, volumeLength)), int.Parse(digits.Substring(volumeLength + 2)));
                }
            }
        }

        private static string Known(string key)
        {
            return key == null ? null : KnownNames.GetValueOrDefault(key);
        }

        private static string[] Parse(Regex regex, string value)
        {
            var match = value == null ? null : regex.Match(value.Trim());

            return match?.Success == true ? match.Groups.Cast<Group>().Select(g => g.Value).ToArray() : null;
        }
    }
}
