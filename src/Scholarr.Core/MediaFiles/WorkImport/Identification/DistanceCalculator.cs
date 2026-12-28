using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation;
using Scholarr.Core.Books;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public static class DistanceCalculator
    {
        private static readonly Logger Logger = ScholarrLogger.GetLogger(typeof(DistanceCalculator));

        public static readonly List<string> VariousAuthorIds = new List<string> { "89ad4ac3-39f7-470e-963a-56509c546377" };

        private static readonly Regex WordRegex = new Regex(@"[\p{L}\p{Nd}]+", RegexOptions.Compiled);
        private static readonly RegexReplace StripCollectionRegex = new RegexReplace(@"\([^\)].+?\)$", string.Empty, RegexOptions.Compiled);

        private static readonly RegexReplace CleanTitleCruft = new RegexReplace(@"\((?:unabridged)\)", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly List<string> EbookFormats = new List<string> { "Kindle Edition", "Nook", "ebook" };

        private static readonly List<string> AudiobookFormats = new List<string> { "Audiobook", "Audio CD", "Audio Cassette", "Audible Audio", "CD-ROM", "MP3 CD" };

        // One title is the start of the other, such as without its subtitle, or they share most of their words
        public static bool TitlesAgree(string first, string second)
        {
            var a = TitleWords(first);
            var b = TitleWords(second);

            if (a.Count == 0 || b.Count == 0)
            {
                return false;
            }

            var (shorter, longer) = a.Count <= b.Count ? (a, b) : (b, a);
            var start = shorter.Count - 1;

            // A long title may be cut off inside its last word, as in a file's name
            var begins = shorter.Take(start).SequenceEqual(longer.Take(start)) &&
                         (shorter[start] == longer[start] || (start >= 3 && longer[start].StartsWith(shorter[start])));

            return begins ||
                   a.Intersect(b).Count() >= 0.75 * Math.Max(a.Distinct().Count(), b.Distinct().Count());
        }

        public static List<string> TitleWords(string title)
        {
            return WordRegex.Matches(title.ToLowerInvariant().RemoveAccent()).Select(m => m.Value).ToList();
        }

        private static bool HasDoi(List<LocalWork> localTracks, WorkVersion workVersion)
        {
            var doi = localTracks.First().FileTrackInfo.Doi;

            return doi.IsNotNullOrWhiteSpace() && doi.Equals(workVersion.Work.Value.Doi, StringComparison.OrdinalIgnoreCase);
        }

        public static Distance WorkDistance(List<LocalWork> localTracks, WorkVersion workVersion)
        {
            var dist = new Distance();

            // the most common list of authors reported by a file
            var fileAuthors = localTracks.Select(x => x.FileTrackInfo.Authors.Where(a => a.IsNotNullOrWhiteSpace()).ToList())
                .GroupBy(x => x.ConcatToString())
                .OrderByDescending(x => x.Count())
                .First()
                .First();

            var authors = GetAuthorVariants(fileAuthors);

            dist.AddString("researcher", authors, workVersion.Work.Value.ResearcherMetadata.Value.Name);
            Logger.Trace("researcher: '{0}' vs '{1}'; {2}", authors.ConcatToString("' or '"), workVersion.Work.Value.ResearcherMetadata.Value.Name, dist.NormalizedDistance());

            var title = localTracks.MostCommon(x => x.FileTrackInfo.WorkTitle) ?? "";
            var titleOptions = new List<string> { workVersion.Title };
            if (titleOptions[0].Contains("#"))
            {
                titleOptions.Add(StripCollectionRegex.Replace(titleOptions[0]));
            }

            var (maintitle, _) = workVersion.Title.SplitWorkTitle(workVersion.Work.Value.ResearcherMetadata.Value.Name);
            if (!titleOptions.Contains(maintitle))
            {
                titleOptions.Add(maintitle);
            }

            if (workVersion.Work.Value.CollectionLinks?.Value?.Any() ?? false)
            {
                foreach (var l in workVersion.Work.Value.CollectionLinks.Value)
                {
                    if (l.Collection?.Value?.Title?.IsNotNullOrWhiteSpace() ?? false)
                    {
                        titleOptions.Add($"{l.Collection.Value.Title} {l.Position} {workVersion.Title}");
                        titleOptions.Add($"{l.Collection.Value.Title} Book {l.Position} {workVersion.Title}");
                        titleOptions.Add($"{workVersion.Title} {l.Collection.Value.Title} {l.Position}");
                        titleOptions.Add($"{workVersion.Title} {l.Collection.Value.Title} Book {l.Position}");
                    }
                }
            }

            var fileTitles = new[] { title, CleanTitleCruft.Replace(title) }.Distinct().ToList();

            dist.AddString("work", fileTitles, titleOptions);
            Logger.Trace("work: '{0}' vs '{1}'; {2}", fileTitles.ConcatToString("' or '"), titleOptions.ConcatToString("' or '"), dist.NormalizedDistance());

            // Unrelated titles still score about 75% alike above, so with the right author any paper would do
            if (title.IsNotNullOrWhiteSpace() &&
                MediaFileExtensions.TextExtensions.Contains(localTracks.First().Path.GetPathExtension()) &&
                !HasDoi(localTracks, workVersion) &&
                !fileTitles.Any(f => titleOptions.Any(t => TitlesAgree(f, t))))
            {
                dist.AddBool("wrong_title", true);
                Logger.Trace("wrong title; {0}", dist.NormalizedDistance());
            }

            var isbn = localTracks.MostCommon(x => x.FileTrackInfo.Isbn);
            if (isbn.IsNotNullOrWhiteSpace() && workVersion.Isbn13.IsNotNullOrWhiteSpace())
            {
                dist.AddBool("isbn", isbn != workVersion.Isbn13);
                Logger.Trace("isbn: '{0}' vs '{1}'; {2}", isbn, workVersion.Isbn13, dist.NormalizedDistance());
            }
            else if (isbn.IsNullOrWhiteSpace() != workVersion.Isbn13.IsNullOrWhiteSpace())
            {
                dist.AddBool("isbn_missing", true);
                Logger.Trace("isbn: '{0}' vs '{1}'; {2}", isbn, workVersion.Isbn13, dist.NormalizedDistance());
            }

            var asin = localTracks.MostCommon(x => x.FileTrackInfo.Asin);
            if (asin.IsNotNullOrWhiteSpace() && workVersion.Asin.IsNotNullOrWhiteSpace())
            {
                dist.AddBool("asin", asin != workVersion.Asin);
                Logger.Trace("asin: '{0}' vs '{1}'; {2}", asin, workVersion.Asin, dist.NormalizedDistance());
            }
            else if (asin.IsNullOrWhiteSpace() != workVersion.Asin.IsNullOrWhiteSpace())
            {
                dist.AddBool("asin_missing", true);
                Logger.Trace("asin: '{0}' vs '{1}'; {2}", asin, workVersion.Asin, dist.NormalizedDistance());
            }

            // Year
            var localYear = localTracks.MostCommon(x => x.FileTrackInfo.Year);
            if (localYear > 0 && workVersion.ReleaseDate.HasValue)
            {
                var workYear = workVersion.ReleaseDate?.Year ?? 0;
                if (localYear == workYear)
                {
                    dist.Add("year", 0.0);
                }
                else
                {
                    var remoteYear = workYear;
                    var diff = Math.Abs(localYear - remoteYear);
                    var diff_max = Math.Abs(DateTime.Now.Year - remoteYear);
                    dist.AddRatio("year", diff, diff_max);
                }

                Logger.Trace($"year: {localYear} vs {workVersion.ReleaseDate?.Year}; {dist.NormalizedDistance()}");
            }

            // Language - only if set for both the local work and remote version
            var localLanguage = localTracks.MostCommon(x => x.FileTrackInfo.Language).CanonicalizeLanguage();
            var workVersionLanguage = workVersion.Language.CanonicalizeLanguage();
            if (localLanguage.IsNotNullOrWhiteSpace() && workVersionLanguage.IsNotNullOrWhiteSpace())
            {
                dist.AddBool("language", localLanguage != workVersionLanguage);
                Logger.Trace($"language: {localLanguage} vs {workVersionLanguage}; {dist.NormalizedDistance()}");
            }

            // Publisher - only if set for both the local work and remote version
            var localPublisher = localTracks.MostCommon(x => x.FileTrackInfo.Publisher);
            var workVersionPublisher = workVersion.Publisher;
            if (localPublisher.IsNotNullOrWhiteSpace() && workVersionPublisher.IsNotNullOrWhiteSpace())
            {
                dist.AddString("publisher", localPublisher, workVersionPublisher);
                Logger.Trace($"publisher: {localPublisher} vs {workVersionPublisher}; {dist.NormalizedDistance()}");
            }

            // try to tilt it towards the correct "type" of release
            var isAudio = MediaFileExtensions.AudioExtensions.Contains(localTracks.First().Path.GetPathExtension());

            if (workVersion.Format.IsNotNullOrWhiteSpace())
            {
                if (!isAudio)
                {
                    // text books should prefer ebook formats
                    dist.AddBool("file_format", !EbookFormats.Contains(workVersion.Format));

                    // text books should not match audio entries
                    dist.AddBool("wrong_format", AudiobookFormats.Contains(workVersion.Format));
                }
                else
                {
                    // audio books should prefer audio formats
                    dist.AddBool("audio_format", !AudiobookFormats.Contains(workVersion.Format));
                }
            }

            return dist;
        }

        public static List<string> GetAuthorVariants(List<string> fileAuthors)
        {
            var authors = new List<string>(fileAuthors);

            if (fileAuthors.Count == 1)
            {
                authors.AddRange(SplitAuthor(fileAuthors[0]));
            }

            foreach (var researcher in fileAuthors)
            {
                if (researcher.Contains(','))
                {
                    var split = researcher.Split(',', 2).Select(x => x.Trim());
                    if (!split.First().Contains(' '))
                    {
                        authors.Add(split.Reverse().ConcatToString(" "));
                    }
                }
            }

            return authors;
        }

        private static List<string> SplitAuthor(string input)
        {
            var seps = new[] { ';', '/' };
            foreach (var sep in seps)
            {
                if (input.Contains(sep))
                {
                    return input.Split(sep).Select(x => x.Trim()).ToList();
                }
            }

            var andSeps = new List<string> { " and ", " & " };
            foreach (var sep in andSeps)
            {
                if (input.Contains(sep))
                {
                    var result = new List<string>();
                    foreach (var s in input.Split(sep).Select(x => x.Trim()))
                    {
                        var s2 = SplitAuthor(s);
                        if (s2.Any())
                        {
                            result.AddRange(s2);
                        }
                        else
                        {
                            result.Add(s);
                        }
                    }

                    return result;
                }
            }

            if (input.Contains(','))
            {
                var split = input.Split(',').Select(x => x.Trim()).ToList();
                if (split[0].Contains(' '))
                {
                    return split;
                }
            }

            return new List<string>();
        }
    }
}
