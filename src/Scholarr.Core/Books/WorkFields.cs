using System.Linq;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    // A work's paper fields, computed once as raw values and named after CSL (Citation Style
    // Language) variables. File-name tokens are a file-safe view of these (#44); a CSL-JSON
    // export and citation API can reuse them (#53).
    public class WorkFields
    {
        private const int TitleShortMaxLength = 50;

        public string Title { get; set; }

        // CSL title-short: the title before the first ':' or '?', cut at a word to at most 50 characters
        public string TitleShort { get; set; }

        // CSL issued (year only); null when the work has no date
        public int? IssuedYear { get; set; }

        // CSL DOI, as published (with its '/')
        public string Doi { get; set; }

        public string ArxivId { get; set; }

        // OpenAlex work type code (article, conference-paper, ...); CSL type mapping is #53
        public string Type { get; set; }

        // CSL container-title: the journal or conference
        public string ContainerTitle { get; set; }

        public string OpenAlexId { get; set; }

        // The paper's first author; the monitored researcher when the work has no author list yet
        public string FirstAuthorLastName { get; set; }

        // CSL citation-key
        public string Citekey { get; set; }

        // The monitored researcher
        public string ResearcherName { get; set; }
        public string ResearcherLastName { get; set; }

        public static WorkFields From(Researcher researcher, WorkVersion workVersion)
        {
            var work = workVersion.Work.Value;
            var firstAuthor = work.WorkAuthors?.Value?.FirstOrDefault();

            return new WorkFields
            {
                Title = workVersion.Title,
                TitleShort = ShortTitle(workVersion.Title),
                IssuedYear = (work.ReleaseDate ?? workVersion.ReleaseDate)?.Year,
                Doi = work.Doi,
                ArxivId = work.ArxivId,
                Type = work.WorkType,
                ContainerTitle = work.VenueName,
                OpenAlexId = work.ForeignWorkId,
                FirstAuthorLastName = firstAuthor == null ? LastName(researcher) : LastName(firstAuthor.Name),
                Citekey = work.Citekey,
                ResearcherName = researcher.Name,
                ResearcherLastName = LastName(researcher)
            };
        }

        public static string ShortTitle(string title)
        {
            title ??= string.Empty;

            var end = title.IndexOfAny(new[] { ':', '?' });
            var shortTitle = (end > 0 ? title.Substring(0, end) : title).Trim();

            if (shortTitle.Length <= TitleShortMaxLength)
            {
                return shortTitle;
            }

            var lastSpace = shortTitle.LastIndexOf(' ', TitleShortMaxLength);

            return shortTitle.Substring(0, lastSpace > 0 ? lastSpace : TitleShortMaxLength).TrimEnd(' ', ',', ';', '-', '.');
        }

        // The last name from "Last, First" (Calibre's rules, as the researcher's sort name uses)
        public static string LastName(Researcher researcher)
        {
            return BeforeComma(researcher.Metadata?.Value?.NameLastFirst ?? researcher.Name.ToLastFirst() ?? string.Empty);
        }

        public static string LastName(string name)
        {
            return BeforeComma(name.ToLastFirst() ?? string.Empty);
        }

        private static string BeforeComma(string lastFirst)
        {
            var comma = lastFirst.IndexOf(',');

            return comma > 0 ? lastFirst.Substring(0, comma).Trim() : lastFirst.Trim();
        }
    }
}
