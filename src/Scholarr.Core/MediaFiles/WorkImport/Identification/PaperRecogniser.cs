using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public interface IPaperRecogniser
    {
        // The work a PDF is, from the library if it is there and otherwise found online, or null
        Work Recognise(LocalWork file);
    }

    // The clues, best first: the DOI or arXiv ID on page 1, the title stored in the PDF, the title in
    // the file's name (#141)
    public class PaperRecogniser : IPaperRecogniser
    {
        private const int MaxIds = 3;
        private const int MinTitleWords = 3;

        // Fewer words than this and page 1 is a scan or a cover, which says nothing about the title
        private const int MinPageWords = 30;

        private static readonly Regex Brackets = new (@"\[[^\]]*\]?", RegexOptions.Compiled);
        private static readonly Regex YearAtEnd = new (@"\s*\((?:19|20)\d{2}\)[^()]*$", RegexOptions.Compiled);
        private static readonly Regex Year = new (@"^\(?(?:19|20)\d{2}\)?$", RegexOptions.Compiled);

        private readonly IFirstPageCheck _firstPage;
        private readonly IWorkService _workService;
        private readonly ISearchForNewWork _search;
        private readonly Logger _logger;

        public PaperRecogniser(IFirstPageCheck firstPage, IWorkService workService, ISearchForNewWork search, Logger logger)
        {
            _firstPage = firstPage;
            _workService = workService;
            _search = search;
            _logger = logger;
        }

        public Work Recognise(LocalWork file)
        {
            var page = _firstPage.Read(file.Path) ?? string.Empty;
            var stored = Titles(file.FileTrackInfo?.WorkTitle);
            var named = Titles(Path.GetFileNameWithoutExtension(file.Path));

            return ById(page, stored.Concat(named).ToList()) ??
                   ByTitle(page, stored, file) ??
                   ByTitle(page, named.Except(stored).ToList(), file);
        }

        private Work ById(string page, List<string> titles)
        {
            var (dois, arxivIds) = FirstPageCheck.Ids(page);

            foreach (var (doi, arxivId) in dois.Select(d => (d, (string)null)).Concat(arxivIds.Select(a => ((string)null, a))).Take(MaxIds))
            {
                var works = _workService.FindByDoiOrArxivId(doi, arxivId);

                if (works.Empty())
                {
                    works = Online(() => _search.SearchByDoi(doi ?? "10.48550/arxiv." + arxivId));
                }

                // Page 1 may also name a paper it cites
                var work = works.FirstOrDefault(w => FirstPageCheck.HasTitle(page, w.Title) || titles.Any(t => Agree(t, w.Title)));

                if (work != null)
                {
                    _logger.Debug("Recognised {0} by {1} on page 1", work, doi ?? arxivId);
                    return work;
                }
            }

            return null;
        }

        private Work ByTitle(string page, List<string> titles, LocalWork file)
        {
            if (titles.Empty())
            {
                return null;
            }

            var ids = _workService.GetTitles().Where(w => titles.Any(t => Agree(t, w.Value))).Select(w => w.Key).ToList();
            var work = ids.Empty() ? null : OnlyOne(_workService.GetWorks(ids).Where(w => !IsAnother(page, w)), titles);

            // The last title is the shortest, without the names before it
            work ??= !IsLong(titles.Last()) ? null : OnlyOne(Online(() => _search.SearchForNewWork(titles.Last(), null))
                .Where(w => titles.Any(t => Agree(t, w.Title)) && !IsAnother(page, w) && NamesResearcher(page, file, w)), titles);

            if (work != null)
            {
                _logger.Debug("Recognised {0} by the title '{1}'", work, titles.Last());
            }

            return work;
        }

        // A search result that is in the library is the library's work
        private List<Work> Online(Func<List<Work>> search)
        {
            try
            {
                return search().Select(w => _workService.FindById(w.ForeignWorkId) ?? w).ToList();
            }
            catch (MetadataProviderException e)
            {
                _logger.Info(e, "Skipping search due to metadata provider error");
                return new List<Work>();
            }
        }

        private static Work OnlyOne(IEnumerable<Work> works, List<string> titles)
        {
            var found = works.ToList();

            // The same title is a better match than one that only begins with it
            var same = found.Where(w => titles.Any(t => FirstPageCheck.Squash(t) == FirstPageCheck.Squash(w.Title))).ToList();
            var best = same.Any() ? same : found;

            return best.Count == 1 ? best[0] : null;
        }

        private static bool IsAnother(string page, Work work)
        {
            var (confirmed, other) = FirstPageCheck.Compare(page, work);

            if (confirmed)
            {
                return false;
            }

            var words = DistanceCalculator.TitleWords(page).ToHashSet();
            var title = DistanceCalculator.TitleWords(work.Title).Distinct().ToList();

            return other != null || (words.Count >= MinPageWords && title.Count(words.Contains) < 0.75 * title.Count);
        }

        // Without this a short title such as "Introduction to Algorithms" would bring in anyone's paper
        private static bool NamesResearcher(string page, LocalWork file, Work work)
        {
            var text = string.Join(" ", new[] { page, Path.GetFileNameWithoutExtension(file.Path) }.Concat(file.FileTrackInfo?.Authors ?? new List<string>()));
            var surname = DistanceCalculator.TitleWords(work.ResearcherMetadata?.Value?.Name ?? string.Empty).LastOrDefault();

            return surname != null && DistanceCalculator.TitleWords(text).Contains(surname);
        }

        // "Name - 2018 - Title (2018) [Published Version] PDF" may be a title from any of its dashes on
        private static List<string> Titles(string text)
        {
            var parts = YearAtEnd.Replace(Brackets.Split(text ?? string.Empty)[0].Replace('_', ' '), string.Empty).Split(" - ");
            var titles = new List<string>();

            for (var i = 0; i < Math.Min(parts.Length, 3) && (i < 2 || Year.IsMatch(parts[1].Trim())); i++)
            {
                titles.Add(string.Join(" - ", parts.Skip(i)).Trim());
            }

            return titles.Where(t => t.IsNotNullOrWhiteSpace()).ToList();
        }

        // A word or two begin many titles, so then it has to be the whole title
        private static bool Agree(string title, string other)
        {
            return IsLong(title) ? DistanceCalculator.TitlesAgree(title, other) : FirstPageCheck.Squash(title) == FirstPageCheck.Squash(other);
        }

        private static bool IsLong(string title)
        {
            return DistanceCalculator.TitleWords(title).Count >= MinTitleWords;
        }
    }
}
