using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.OpenAlex;

namespace Scholarr.Core.MetadataSource.Crossref
{
    // Maps a Crossref work into the library model (docs/metadata-mapping.md). Crossref records have
    // no OpenAlex ID, so ForeignBookId holds the bare DOI; the merge with OpenAlex matches on it.
    public static class CrossrefMapper
    {
        // Crossref type -> OpenAlex type, so metadata profiles skip the same types whichever
        // provider a work came from. Anything else becomes "other".
        private static readonly Dictionary<string, string> WorkTypes = new (StringComparer.OrdinalIgnoreCase)
        {
            { "journal-article", "article" },
            { "proceedings-article", "conference-paper" },
            { "posted-content", "preprint" },
            { "book-chapter", "book-chapter" },
            { "book-section", "book-chapter" },
            { "book-part", "book-chapter" },
            { "book", "book" },
            { "monograph", "book" },
            { "edited-book", "book" },
            { "reference-book", "book" },
            { "reference-entry", "reference-entry" },
            { "dataset", "dataset" },
            { "dissertation", "dissertation" },
            { "report", "report" },
            { "standard", "standard" },
            { "peer-review", "peer-review" },
            { "grant", "grant" },
            { "component", "supplementary-materials" },
            { "journal-issue", "paratext" },
            { "journal-volume", "paratext" },
            { "journal", "paratext" },
            { "proceedings", "paratext" }
        };

        private static readonly Regex JatsTitle = new (@"<jats:title[^>]*>.*?</jats:title>", RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase);
        private static readonly Regex Tag = new (@"<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex PageRange = new (@"^\s*(\d+)\s*[-–]\s*(\d+)\s*$", RegexOptions.Compiled);

        public static Work MapWork(CrossrefWorkResource resource)
        {
            var doi = OpenAlexProxy.BareDoi(resource.Doi);
            var title = resource.Title?.FirstOrDefault(t => t.IsNotNullOrWhiteSpace())?.CleanSpaces() ?? OpenAlexMapper.UntitledWork;
            var released = ParseDate(resource.Issued) ?? ParseDate(resource.Published);

            var work = new Work
            {
                ForeignWorkId = doi,
                AnyVersionOk = true, // Best available Version, until a copy is pinned (#64)
                ForeignVersionId = doi,
                TitleSlug = doi,
                Title = title,
                CleanTitle = Parser.Parser.CleanResearcherName(title),
                ReleaseDate = released,
                WorkType = WorkType(resource.Type),
                Doi = doi,
                Volume = resource.Volume.IsNullOrWhiteSpace() ? null : resource.Volume.Trim(),
                Issue = resource.Issue.IsNullOrWhiteSpace() ? null : resource.Issue.Trim(),
                Pages = resource.Page.IsNullOrWhiteSpace() ? null : resource.Page.Trim(),
                Genres = new List<string>(),
                Links = new List<Links> { new Links { Url = "https://doi.org/" + doi, Name = "DOI" } },
                RelatedWorks = new List<int>()
            };

            var workVersion = new WorkVersion
            {
                ForeignVersionId = doi,
                TitleSlug = doi,
                Title = title,
                Overview = StripJats(resource.Abstract) ?? string.Empty,
                Publisher = resource.Publisher,
                PageCount = PageCount(resource.Page),
                ReleaseDate = released,
                IsEbook = true,
                Ratings = new Ratings(),
                Monitored = true
            };

            if (resource.Url.IsNotNullOrWhiteSpace())
            {
                workVersion.Links.Add(new Links { Url = resource.Url, Name = resource.Publisher ?? "Landing page" });
            }

            work.Versions = new List<WorkVersion> { workVersion };

            return work;
        }

        public static string WorkType(string crossrefType)
        {
            if (crossrefType.IsNullOrWhiteSpace())
            {
                return null;
            }

            return WorkTypes.TryGetValue(crossrefType.Trim(), out var type) ? type : "other";
        }

        // Crossref abstracts are JATS XML: drop the "Abstract" heading and the tags, keep the text
        public static string StripJats(string abstractXml)
        {
            if (abstractXml.IsNullOrWhiteSpace())
            {
                return null;
            }

            var text = WebUtility.HtmlDecode(Tag.Replace(JatsTitle.Replace(abstractXml, " "), " ")).CleanSpaces();

            return text.IsNullOrWhiteSpace() ? null : text;
        }

        // [[2006, 2]] -> 2006-02-01; a missing month or day counts as the first
        public static DateTime? ParseDate(CrossrefDateResource date)
        {
            var parts = date?.DateParts?.FirstOrDefault();
            var year = parts?.ElementAtOrDefault(0);

            if (year is null or <= 0)
            {
                return null;
            }

            var month = Math.Clamp(parts.ElementAtOrDefault(1) ?? 1, 1, 12);
            var day = Math.Clamp(parts.ElementAtOrDefault(2) ?? 1, 1, DateTime.DaysInMonth(year.Value, month));

            return new DateTime(year.Value, month, day, 0, 0, 0, DateTimeKind.Utc);
        }

        // "436-444" -> 9; article numbers such as "e1234" give 0 (unknown)
        public static int PageCount(string page)
        {
            var match = page == null ? null : PageRange.Match(page);

            if (match is { Success: true } && int.TryParse(match.Groups[1].Value, out var first) && int.TryParse(match.Groups[2].Value, out var last) && last >= first)
            {
                return last - first + 1;
            }

            return 0;
        }
    }
}
