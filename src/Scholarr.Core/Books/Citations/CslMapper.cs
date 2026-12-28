using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books.Citations
{
    public static class CslMapper
    {
        private const string EBooks = " eBooks";

        // From OpenAlex's work types; anything else is a "document"
        private static readonly Dictionary<string, string> Types = new ()
        {
            { "article", "article-journal" },
            { "review", "article-journal" },
            { "editorial", "article-journal" },
            { "letter", "article-journal" },
            { "erratum", "article-journal" },
            { "retraction", "article-journal" },
            { "preprint", "article" },
            { "conference-paper", "paper-conference" },
            { "conference-abstract", "paper-conference" },
            { "book", "book" },
            { "book-chapter", "chapter" },
            { "book-review", "review-book" },
            { "peer-review", "review" },
            { "dissertation", "thesis" },
            { "report", "report" },
            { "dataset", "dataset" },
            { "software", "software" },
            { "standard", "standard" },
            { "reference-entry", "entry" }
        };

        // These come from a publisher or an archive, not in a journal
        private static readonly HashSet<string> OnTheirOwn = new () { "article", "book", "thesis", "report", "dataset", "software", "standard" };

        // CSL-JSON knows only these tags in a title
        private static readonly Regex LeadingZeros = new (@"^0+(?=[1-9]\d*$)", RegexOptions.Compiled);
        private static readonly Regex OtherTags = new (@"<(?!/?(i|b|sub|sup)>)/?[a-zA-Z][^>]*>", RegexOptions.Compiled);

        public static CslItem From(Work work, string researcherName)
        {
            var type = Types.GetValueOrDefault(work.WorkType ?? string.Empty, "document");
            var arxiv = work.ArxivId.IsNullOrWhiteSpace() ? null : "arXiv:" + work.ArxivId;
            var venue = work.VenueName.IsNullOrWhiteSpace() ? null : work.VenueName.Trim();

            // OpenAlex files books and chapters under names such as "Cambridge University Press eBooks"
            var isPublisher = OnTheirOwn.Contains(type) || venue?.EndsWith(EBooks) == true;
            var authors = (work.WorkAuthors?.Value ?? new List<WorkAuthor>()).OrderBy(a => a.Position).Select(a => a.Name).ToList();

            if (authors.Empty() && researcherName.IsNotNullOrWhiteSpace())
            {
                authors.Add(researcherName);
            }

            return new CslItem
            {
                Id = work.Citekey ?? work.ForeignWorkId,
                CitationKey = work.Citekey,
                Type = type,
                Title = OtherTags.Replace(work.Title ?? string.Empty, string.Empty).CleanSpaces(),
                Author = authors.Any() ? authors.Select(CslName.From).ToList() : null,
                Issued = Date(work.ReleaseDate),
                ContainerTitle = isPublisher ? null : venue,
                Publisher = isPublisher ? WithoutEBooks(venue) : null,
                Volume = Number(work.Volume),
                Issue = Number(work.Issue),
                Page = work.Pages,
                Number = type == "article" ? arxiv : null,
                Doi = work.Doi.IsNullOrWhiteSpace() ? null : work.Doi,
                Url = work.Doi.IsNullOrWhiteSpace() && arxiv != null ? "https://arxiv.org/abs/" + work.ArxivId : null,
                Note = arxiv
            };
        }

        // OpenAlex gives 1 January when only the year is known
        private static CslDate Date(DateTime? date)
        {
            if (date == null)
            {
                return null;
            }

            var d = date.Value;
            var parts = d.Month == 1 && d.Day == 1 ? new List<int> { d.Year } : new List<int> { d.Year, d.Month, d.Day };

            return new CslDate { DateParts = new List<List<int>> { parts } };
        }

        private static string WithoutEBooks(string venue)
        {
            return venue?.EndsWith(EBooks) == true ? venue.Substring(0, venue.Length - EBooks.Length) : venue;
        }

        // Some journals number their issues 01, 02; no citation style writes the zero
        private static string Number(string value)
        {
            return value == null ? null : LeadingZeros.Replace(value, string.Empty);
        }
    }
}
