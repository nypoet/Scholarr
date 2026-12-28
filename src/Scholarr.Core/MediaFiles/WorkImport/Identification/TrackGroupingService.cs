using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public interface ITrackGroupingService
    {
        List<LocalWorkVersion> GroupTracks(List<LocalWork> localTracks);
    }

    public class TrackGroupingService : ITrackGroupingService
    {
        private static readonly Logger _logger = ScholarrLogger.GetLogger(typeof(TrackGroupingService));

        private static readonly List<string> MultiDiscMarkers = new () { @"dis[ck]", @"cd" };
        private static readonly string MultiDiscPatternFormat = @"^(?<root>.*%s[\W_]*)\d";
        private static readonly List<string> VariousAuthorTitles = new () { "", "various authors", "various", "va", "unknown" };

        public List<LocalWorkVersion> GroupTracks(List<LocalWork> localTracks)
        {
            _logger.ProgressInfo($"Grouping {localTracks.Count} files");

            var releases = new List<LocalWorkVersion>();

            // text files are always single file releases
            var textFiles = localTracks.Where(x => MediaFileExtensions.TextExtensions.Contains(Path.GetExtension(x.Path))).ToList();

            foreach (var file in textFiles)
            {
                releases.Add(new LocalWorkVersion(new List<LocalWork> { file }));
            }

            // first attempt, assume grouped by folder
            var unprocessed = new List<LocalWork>();
            foreach (var group in GroupTracksByDirectory(localTracks.Except(textFiles).ToList()))
            {
                var tracks = group.ToList();
                if (LooksLikeSingleRelease(tracks))
                {
                    releases.Add(new LocalWorkVersion(tracks));
                }
                else
                {
                    unprocessed.AddRange(tracks);
                }
            }

            // If anything didn't get grouped correctly, try grouping by Work (to pick up VA)
            var unprocessed2 = new List<LocalWork>();
            foreach (var group in unprocessed.GroupBy(x => x.FileTrackInfo.WorkTitle))
            {
                _logger.Debug("Falling back to grouping by work tag");
                var tracks = group.ToList();
                if (LooksLikeSingleRelease(tracks))
                {
                    releases.Add(new LocalWorkVersion(tracks));
                }
                else
                {
                    unprocessed2.AddRange(tracks);
                }
            }

            // Finally fall back to grouping by Work/Author pair
            foreach (var group in unprocessed2.GroupBy(x => new { x.FileTrackInfo.AuthorTitle, x.FileTrackInfo.WorkTitle }))
            {
                _logger.Debug("Falling back to grouping by work+researcher tag");
                releases.Add(new LocalWorkVersion(group.ToList()));
            }

            return releases;
        }

        private static bool HasCommonEntry(IEnumerable<string> values, double threshold, double fuzz)
        {
            var groups = values.GroupBy(x => x).OrderByDescending(x => x.Count());
            var distinctCount = groups.Count();
            var mostCommonCount = groups.First().Count();
            var mostCommonEntry = groups.First().Key;
            var totalCount = values.Count();

            // merge groups that are close to the most common value
            foreach (var group in groups.Skip(1))
            {
                if (mostCommonEntry.IsNotNullOrWhiteSpace() &&
                    group.Key.IsNotNullOrWhiteSpace() &&
                    mostCommonEntry.LevenshteinCoefficient(group.Key) > fuzz)
                {
                    distinctCount--;
                    mostCommonCount += group.Count();
                }
            }

            _logger.Trace($"DistinctCount {distinctCount} MostCommonCount {mostCommonCount} TotalCout {totalCount}");

            if (distinctCount > 1 &&
                (distinctCount / (double)totalCount > threshold ||
                 mostCommonCount / (double)totalCount < 1 - threshold))
            {
                return false;
            }

            return true;
        }

        public static bool LooksLikeSingleRelease(List<LocalWork> tracks)
        {
            // returns true if we think all the tracks belong to a single release

            // author/work tags must be the same for 75% of tracks, with no more than 25% having different values
            // (except in the case of various authors)
            const double workTagThreshold = 0.25;
            const double researcherTagThreshold = 0.25;
            const double tagFuzz = 0.9;

            // check that any Work/Release MBID is unique
            if (tracks.Select(x => x.FileTrackInfo.WorkMBId).Distinct().Count(x => x.IsNotNullOrWhiteSpace()) > 1 ||
                tracks.Select(x => x.FileTrackInfo.ReleaseMBId).Distinct().Count(x => x.IsNotNullOrWhiteSpace()) > 1)
            {
                _logger.Trace("LooksLikeSingleRelease: MBIDs are not unique");
                return false;
            }

            // check that there's a common work tag.
            var workTags = tracks.Select(x => x.FileTrackInfo.WorkTitle);
            if (!HasCommonEntry(workTags, workTagThreshold, tagFuzz))
            {
                _logger.Trace("LooksLikeSingleRelease: No common work tag");
                return false;
            }

            // If not various authors, make sure authors are sensible
            if (!IsVariousAuthors(tracks))
            {
                var authorTags = tracks.Select(x => x.FileTrackInfo.AuthorTitle);
                if (!HasCommonEntry(authorTags, researcherTagThreshold, tagFuzz))
                {
                    _logger.Trace("LooksLikeSingleRelease: No common researcher tag");
                    return false;
                }
            }

            return true;
        }

        public static bool IsVariousAuthors(List<LocalWork> tracks)
        {
            // checks whether most common title is a known VA title
            // Also checks whether more than 75% of tracks have a distinct author and that the most common author
            // is responsible for < 25% of tracks
            const double researcherTagThreshold = 0.75;
            const double tagFuzz = 0.9;

            var authorTags = tracks.Select(x => x.FileTrackInfo.AuthorTitle).ToList();

            if (!HasCommonEntry(authorTags, researcherTagThreshold, tagFuzz))
            {
                return true;
            }

            if (VariousAuthorTitles.Contains(authorTags.GroupBy(x => x).OrderByDescending(x => x.Count()).First().Key, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private IEnumerable<List<LocalWork>> GroupTracksByDirectory(List<LocalWork> tracks)
        {
            // we want to check for layouts like:
            // xx/CD1/1.mp3
            // xx/CD2/1.mp3
            // or
            // yy Disc 1/1.mp3
            // yy Disc 2/1.mp3
            // and group them.

            // we only bother doing this for the immediate parent directory.
            var trackFolders = tracks.Select(x => Tuple.Create(x, Path.GetDirectoryName(x.Path))).ToList();

            var distinctFolders = trackFolders.Select(x => x.Item2).Distinct().ToList();
            distinctFolders.Sort();

            _logger.Trace("Folders:\n{0}", string.Join("\n", distinctFolders));

            Regex subdirRegex = null;
            var output = new List<LocalWork>();
            foreach (var folder in distinctFolders)
            {
                if (subdirRegex != null)
                {
                    if (subdirRegex.IsMatch(folder))
                    {
                        // current folder continues match, so append output
                        output.AddRange(tracks.Where(x => x.Path.StartsWith(folder)));
                        continue;
                    }
                }

                // we have finished a multi disc match.  yield the previous output
                // and check current folder
                if (output.Count > 0)
                {
                    _logger.Trace("Yielding from 1:\n{0}", string.Join("\n", output));
                    yield return output;

                    output = new List<LocalWork>();
                }

                // reset and put current folder into output
                subdirRegex = null;
                var currentTracks = trackFolders.Where(x => x.Item2.Equals(folder, DiskProviderBase.PathStringComparison))
                    .Select(x => x.Item1);
                output.AddRange(currentTracks);

                // check if the start of another multi disc match
                foreach (var marker in MultiDiscMarkers)
                {
                    // check if this is the first of a multi-disc set of folders
                    var pattern = MultiDiscPatternFormat.Replace("%s", marker);
                    var multiStartRegex = new Regex(pattern, RegexOptions.IgnoreCase);

                    var match = multiStartRegex.Match(folder);
                    if (match.Success)
                    {
                        var subdirPattern = $"^{Regex.Escape(match.Groups["root"].ToString())}\\d+$";
                        subdirRegex = new Regex(subdirPattern, RegexOptions.IgnoreCase);
                        break;
                    }
                }

                if (subdirRegex == null)
                {
                    // not the start of a multi-disc match, yield
                    _logger.Trace("Yielding from 2:\n{0}", string.Join("\n", output));
                    yield return output;

                    // reset output
                    output = new List<LocalWork>();
                }
            }

            // return the final stored output
            if (output.Count > 0)
            {
                _logger.Trace("Yielding final:\n{0}", string.Join("\n", output));
                yield return output;
            }
        }
    }
}
