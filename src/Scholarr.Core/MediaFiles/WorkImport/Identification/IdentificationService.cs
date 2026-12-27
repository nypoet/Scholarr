using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.MediaFiles.WorkImport.Aggregation;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public interface IIdentificationService
    {
        List<LocalWorkVersion> Identify(List<LocalWork> localTracks, IdentificationOverrides idOverrides, ImportDecisionMakerConfig config);
    }

    public class IdentificationService : IIdentificationService
    {
        private readonly ITrackGroupingService _trackGroupingService;
        private readonly IMetadataTagService _metadataTagService;
        private readonly IAugmentingService _augmentingService;
        private readonly ICandidateService _candidateService;
        private readonly Logger _logger;

        public IdentificationService(ITrackGroupingService trackGroupingService,
                                     IMetadataTagService metadataTagService,
                                     IAugmentingService augmentingService,
                                     ICandidateService candidateService,
                                     Logger logger)
        {
            _trackGroupingService = trackGroupingService;
            _metadataTagService = metadataTagService;
            _augmentingService = augmentingService;
            _candidateService = candidateService;
            _logger = logger;
        }

        public List<LocalWorkVersion> GetLocalWorkReleases(List<LocalWork> localTracks, bool singleRelease)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            List<LocalWorkVersion> releases;
            if (singleRelease)
            {
                releases = new List<LocalWorkVersion> { new LocalWorkVersion(localTracks) };
            }
            else
            {
                releases = _trackGroupingService.GroupTracks(localTracks);
            }

            _logger.Debug($"Sorted {localTracks.Count} tracks into {releases.Count} releases in {watch.ElapsedMilliseconds}ms");

            foreach (var localRelease in releases)
            {
                try
                {
                    _augmentingService.Augment(localRelease);
                }
                catch (AugmentingFailedException)
                {
                    _logger.Warn($"Augmentation failed for {localRelease}");
                }
            }

            return releases;
        }

        public List<LocalWorkVersion> Identify(List<LocalWork> localTracks, IdentificationOverrides idOverrides, ImportDecisionMakerConfig config)
        {
            // 1 group localTracks so that we think they represent a single release
            // 2 get candidates given specified researcher, work and release.  Candidates can include extra files already on disk.
            // 3 find best candidate
            var watch = System.Diagnostics.Stopwatch.StartNew();

            _logger.Debug("Starting book identification");

            var releases = GetLocalWorkReleases(localTracks, config.SingleRelease);

            var i = 0;
            foreach (var localRelease in releases)
            {
                i++;
                _logger.ProgressInfo($"Identifying work {i}/{releases.Count}");
                _logger.Debug($"Identifying work files:\n{localRelease.LocalWorks.Select(x => x.Path).ConcatToString("\n")}");

                try
                {
                    IdentifyRelease(localRelease, idOverrides, config);
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Error identifying release");
                }
            }

            watch.Stop();

            _logger.Debug($"Track identification for {localTracks.Count} tracks took {watch.ElapsedMilliseconds}ms");

            return releases;
        }

        private List<LocalWork> ToLocalTrack(IEnumerable<WorkFile> trackfiles, LocalWorkVersion localRelease)
        {
            var scanned = trackfiles.Join(localRelease.LocalWorks, t => t.Path, l => l.Path, (track, localTrack) => localTrack);
            var toScan = trackfiles.ExceptBy(t => t.Path, scanned, s => s.Path, StringComparer.InvariantCulture);
            var localTracks = scanned.Concat(toScan.Select(x => new LocalWork
            {
                Path = x.Path,
                Size = x.Size,
                Modified = x.Modified,
                FileTrackInfo = _metadataTagService.ReadTags((FileInfoBase)new FileInfo(x.Path)),
                ExistingFile = true,
                AdditionalFile = true,
                Quality = x.Quality
            }))
            .ToList();

            localTracks.ForEach(x => _augmentingService.Augment(x, true));

            return localTracks;
        }

        private void IdentifyRelease(LocalWorkVersion localWorkRelease, IdentificationOverrides idOverrides, ImportDecisionMakerConfig config)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var usedRemote = false;

            IEnumerable<CandidateWorkVersion> candidateReleases = _candidateService.GetDbCandidatesFromTags(localWorkRelease, idOverrides, config.IncludeExisting);

            // convert all the TrackFiles that represent extra files to List<LocalTrack>
            // local candidates are actually a list so this is fine to enumerate
            var allLocalTracks = ToLocalTrack(candidateReleases
                .SelectMany(x => x.ExistingFiles)
                .DistinctBy(x => x.Path), localWorkRelease);

            _logger.Debug($"Retrieved {allLocalTracks.Count} possible tracks in {watch.ElapsedMilliseconds}ms");

            if (!candidateReleases.Any())
            {
                _logger.Debug("No local candidates found, trying remote");
                candidateReleases = _candidateService.GetRemoteCandidates(localWorkRelease, idOverrides);
                if (!config.AddNewResearchers)
                {
                    candidateReleases = candidateReleases.Where(x => x.WorkVersion.Work.Value.Id > 0 && x.WorkVersion.Work.Value.ResearcherId > 0);
                }

                usedRemote = true;
            }

            GetBestRelease(localWorkRelease, candidateReleases, allLocalTracks, out var seenCandidate);

            // A forced Version is kept even when the file's own metadata looks nothing like it:
            // PDFs often carry no title or a publisher's, and the caller knows the copy (#64)
            if (localWorkRelease.WorkVersion == null && idOverrides?.WorkVersion != null && seenCandidate)
            {
                localWorkRelease.WorkVersion = idOverrides.WorkVersion;
                localWorkRelease.Distance = DistanceCalculator.WorkDistance(localWorkRelease.LocalWorks, idOverrides.WorkVersion);
                localWorkRelease.ExistingTracks = new List<LocalWork>();
                usedRemote = true;
            }

            if (!seenCandidate)
            {
                // can't find any candidates even after using remote search
                // populate the overrides and return
                foreach (var localTrack in localWorkRelease.LocalWorks)
                {
                    localTrack.WorkVersion = idOverrides.WorkVersion;
                    localTrack.Work = idOverrides.Work;
                    localTrack.Researcher = idOverrides.Researcher;
                }

                return;
            }

            // If the result isn't great and we haven't tried remote candidates, try looking for remote candidates
            // The metadata provider may have a better version of a local work
            if (localWorkRelease.Distance.NormalizedDistance() > 0.15 && !usedRemote)
            {
                _logger.Debug("Match not good enough, trying remote candidates");
                candidateReleases = _candidateService.GetRemoteCandidates(localWorkRelease, idOverrides);

                if (!config.AddNewResearchers)
                {
                    candidateReleases = candidateReleases.Where(x => x.WorkVersion.Work.Value.Id > 0);
                }

                GetBestRelease(localWorkRelease, candidateReleases, allLocalTracks, out _);
            }

            _logger.Debug($"Best release found in {watch.ElapsedMilliseconds}ms");

            localWorkRelease.PopulateMatch(config.KeepAllWorkVersions);

            _logger.Debug($"IdentifyRelease done in {watch.ElapsedMilliseconds}ms");
        }

        private void GetBestRelease(LocalWorkVersion localWorkRelease, IEnumerable<CandidateWorkVersion> candidateReleases, List<LocalWork> extraTracksOnDisk, out bool seenCandidate)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();

            _logger.Debug("Matching {0} track files against candidates", localWorkRelease.TrackCount);
            _logger.Trace("Processing files:\n{0}", string.Join("\n", localWorkRelease.LocalWorks.Select(x => x.Path)));

            var bestDistance = localWorkRelease.WorkVersion != null ? localWorkRelease.Distance.NormalizedDistance() : 1.0;
            seenCandidate = false;

            foreach (var candidateRelease in candidateReleases)
            {
                seenCandidate = true;

                var release = candidateRelease.WorkVersion;
                _logger.Debug($"Trying Release {release}");
                var rwatch = System.Diagnostics.Stopwatch.StartNew();

                var extraTrackPaths = candidateRelease.ExistingFiles.Select(x => x.Path).ToList();
                var extraTracks = extraTracksOnDisk.Where(x => extraTrackPaths.Contains(x.Path)).ToList();
                var allLocalTracks = localWorkRelease.LocalWorks.Concat(extraTracks).DistinctBy(x => x.Path).ToList();

                var distance = DistanceCalculator.WorkDistance(allLocalTracks, release);
                var currDistance = distance.NormalizedDistance();

                rwatch.Stop();
                _logger.Debug("Release {0} has distance {1} vs best distance {2} [{3}ms]",
                              release,
                              currDistance,
                              bestDistance,
                              rwatch.ElapsedMilliseconds);
                if (currDistance < bestDistance)
                {
                    bestDistance = currDistance;
                    localWorkRelease.Distance = distance;
                    localWorkRelease.WorkVersion = release;
                    localWorkRelease.ExistingTracks = extraTracks;
                    if (currDistance == 0.0)
                    {
                        break;
                    }
                }
            }

            watch.Stop();
            _logger.Debug($"Best release: {localWorkRelease.WorkVersion} Distance {localWorkRelease.Distance.NormalizedDistance()} found in {watch.ElapsedMilliseconds}ms");
        }
    }
}
