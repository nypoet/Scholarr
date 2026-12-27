using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    // Finds preprints whose published paper is a separate work (#100). Only sure matches count:
    // the same arXiv number, or the same title and authors, and just one paper that fits.
    public static class PreprintMatcher
    {
        // "Introduction" or "Editorial note" says too little about which work it is
        public const int MinTitleWords = 3;

        private static readonly Regex NotLetterOrDigit = new (@"[^\p{L}\p{N}]+", RegexOptions.Compiled);

        // The works that share a title or an arXiv number with another, so the rest need no loading
        public static List<Work> Possible(List<Work> works)
        {
            var titles = works.ToLookup(TitleKey);
            var arxivIds = works.ToLookup(ArxivId);

            return works.Where(w => (TitleKey(w) != null && titles[TitleKey(w)].Count() > 1) ||
                                    (ArxivId(w) != null && arxivIds[ArxivId(w)].Count() > 1)).ToList();
        }

        // Works need their authors loaded
        public static List<(Work Preprint, Work Published)> Find(List<Work> works, ILookup<int, WorkVersion> copies)
        {
            var published = works.Where(w => copies[w.Id].Any(c => c.VersionType == VersionType.Published)).ToList();

            return works
                .Where(w => copies[w.Id].Any() && copies[w.Id].All(c => c.VersionType == VersionType.Preprint))
                .Select(w => (Preprint: w, Fits: published.Where(p => IsSamePaper(w, p)).ToList()))
                .Where(x => x.Fits.Count == 1)
                .Select(x => (x.Preprint, x.Fits.Single()))
                .ToList();
        }

        public static bool IsSamePaper(Work preprint, Work published)
        {
            if (ArxivId(preprint) != null && ArxivId(published) != null)
            {
                return ArxivId(preprint) == ArxivId(published);
            }

            var authors = Surnames(preprint);

            return TitleKey(preprint) != null &&
                   TitleKey(preprint) == TitleKey(published) &&
                   authors.Any() &&
                   authors.SequenceEqual(Surnames(published));
        }

        private static string TitleKey(Work work)
        {
            var words = Words(work.Title);

            return words.Length < MinTitleWords ? null : string.Join(" ", words);
        }

        private static string ArxivId(Work work)
        {
            return work.ArxivId.IsNullOrWhiteSpace() ? null : work.ArxivId;
        }

        // In any order; a preprint often has initials where the paper has first names
        private static List<string> Surnames(Work work)
        {
            return (work.WorkAuthors?.Value ?? new List<WorkAuthor>())
                .Select(a => Words(a.Name).LastOrDefault())
                .Where(n => n != null)
                .OrderBy(n => n, System.StringComparer.Ordinal)
                .ToList();
        }

        private static string[] Words(string text)
        {
            return NotLetterOrDigit.Replace((text ?? string.Empty).RemoveAccent().ToLowerInvariant(), " ")
                .Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
