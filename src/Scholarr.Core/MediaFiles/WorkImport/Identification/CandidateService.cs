using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public interface ICandidateService
    {
        List<CandidateWorkVersion> GetDbCandidatesFromTags(LocalWorkVersion localWorkVersion, IdentificationOverrides idOverrides, bool includeExisting);
        IEnumerable<CandidateWorkVersion> GetRemoteCandidates(LocalWorkVersion localWorkVersion, IdentificationOverrides idOverrides);
    }

    public class CandidateService : ICandidateService
    {
        private readonly ISearchForNewWork _workSearchService;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public CandidateService(ISearchForNewWork workSearchService,
                                IResearcherService researcherService,
                                IWorkService workService,
                                IWorkVersionService workVersionService,
                                IMediaFileService mediaFileService,
                                Logger logger)
        {
            _workSearchService = workSearchService;
            _researcherService = researcherService;
            _workService = workService;
            _workVersionService = workVersionService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public List<CandidateWorkVersion> GetDbCandidatesFromTags(LocalWorkVersion localWorkVersion, IdentificationOverrides idOverrides, bool includeExisting)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();

            // Generally researcher, work and release are null.  But if they're not then limit candidates appropriately.
            // We've tried to make sure that tracks are all for a single release.
            List<CandidateWorkVersion> candidateReleases;

            // if we have a Work ID, use that
            Work tagMbidRelease = null;
            List<CandidateWorkVersion> tagCandidate = null;

            // TODO: select by ISBN?
            // var releaseIds = localEdition.LocalTracks.Select(x => x.FileTrackInfo.ReleaseMBId).Distinct().ToList();
            // if (releaseIds.Count == 1 && releaseIds[0].IsNotNullOrWhiteSpace())
            // {
            //     _logger.Debug("Selecting release from consensus ForeignReleaseId [{0}]", releaseIds[0]);
            //     tagMbidRelease = _releaseService.GetReleaseByForeignReleaseId(releaseIds[0], true);

            //     if (tagMbidRelease != null)
            //     {
            //         tagCandidate = GetDbCandidatesByRelease(new List<BookRelease> { tagMbidRelease }, includeExisting);
            //     }
            // }
            if (idOverrides?.WorkVersion != null)
            {
                var release = idOverrides.WorkVersion;
                _logger.Debug("Version {0} was forced", release);
                candidateReleases = GetDbCandidatesByWorkVersion(new List<WorkVersion> { release }, includeExisting);
            }
            else if (idOverrides?.Work != null)
            {
                // use the release from file tags if it exists and agrees with the specified work
                if (tagMbidRelease?.Id == idOverrides.Work.Id)
                {
                    candidateReleases = tagCandidate;
                }
                else
                {
                    candidateReleases = GetDbCandidatesByWork(idOverrides.Work, includeExisting);
                }
            }
            else if (idOverrides?.Researcher != null)
            {
                // use the release from file tags if it exists and agrees with the specified work
                if (tagMbidRelease?.ResearcherMetadataId == idOverrides.Researcher.ResearcherMetadataId)
                {
                    candidateReleases = tagCandidate;
                }
                else
                {
                    candidateReleases = GetDbCandidatesByResearcher(localWorkVersion, idOverrides.Researcher, includeExisting);
                }
            }
            else
            {
                if (tagMbidRelease != null)
                {
                    candidateReleases = tagCandidate;
                }
                else
                {
                    candidateReleases = GetDbCandidates(localWorkVersion, includeExisting);
                }
            }

            watch.Stop();
            _logger.Debug($"Getting {candidateReleases.Count} candidates from tags for {localWorkVersion.LocalWorks.Count} files took {watch.ElapsedMilliseconds}ms");

            return candidateReleases;
        }

        private List<CandidateWorkVersion> GetDbCandidatesByWorkVersion(List<WorkVersion> workVersions, bool includeExisting)
        {
            // get the local tracks on disk for each work
            var workFiles = workVersions.Select(x => x.WorkId)
                .Distinct()
                .ToDictionary(id => id, id => includeExisting ? _mediaFileService.GetFilesByWork(id) : new List<WorkFile>());

            return workVersions.Select(x => new CandidateWorkVersion
            {
                WorkVersion = x,
                ExistingFiles = workFiles[x.WorkId]
            }).ToList();
        }

        private List<CandidateWorkVersion> GetDbCandidatesByWork(Work work, bool includeExisting)
        {
            // Sort by most voted so less likely to swap to a random release
            return GetDbCandidatesByWorkVersion(_workVersionService.GetWorkVersionsByWork(work.Id)
                                            .OrderByDescending(x => x.Ratings.Popularity)
                                            .ToList(), includeExisting);
        }

        private List<CandidateWorkVersion> GetDbCandidatesByResearcher(LocalWorkVersion localWorkVersion, Researcher researcher, bool includeExisting)
        {
            _logger.Trace("Getting candidates for {0}", researcher);
            var candidateReleases = new List<CandidateWorkVersion>();

            var workTag = localWorkVersion.LocalWorks.MostCommon(x => x.FileTrackInfo.WorkTitle) ?? "";
            if (workTag.IsNotNullOrWhiteSpace())
            {
                var possibleWorks = _workService.GetCandidates(researcher.ResearcherMetadataId, workTag);
                foreach (var work in possibleWorks)
                {
                    candidateReleases.AddRange(GetDbCandidatesByWork(work, includeExisting));
                }

                var possibleWorkVersions = _workVersionService.GetCandidates(researcher.ResearcherMetadataId, workTag);
                candidateReleases.AddRange(GetDbCandidatesByWorkVersion(possibleWorkVersions, includeExisting));
            }

            return candidateReleases;
        }

        private List<CandidateWorkVersion> GetDbCandidates(LocalWorkVersion localWorkVersion, bool includeExisting)
        {
            // most general version, nothing has been specified.
            // get all plausible researchers, then all plausible works, then get releases for each of these.
            var candidateReleases = new List<CandidateWorkVersion>();

            // check if it looks like VA.
            if (TrackGroupingService.IsVariousAuthors(localWorkVersion.LocalWorks))
            {
                var va = _researcherService.FindById(DistanceCalculator.VariousAuthorIds[0]);
                if (va != null)
                {
                    candidateReleases.AddRange(GetDbCandidatesByResearcher(localWorkVersion, va, includeExisting));
                }
            }

            var authorTags = localWorkVersion.LocalWorks.MostCommon(x => x.FileTrackInfo.Authors) ?? new List<string>();
            if (authorTags.Any())
            {
                var variants = DistanceCalculator.GetAuthorVariants(authorTags.Where(x => x.IsNotNullOrWhiteSpace()).ToList());

                foreach (var researcherTag in variants)
                {
                    if (researcherTag.IsNotNullOrWhiteSpace())
                    {
                        var possibleResearchers = _researcherService.GetCandidates(researcherTag);
                        foreach (var researcher in possibleResearchers)
                        {
                            candidateReleases.AddRange(GetDbCandidatesByResearcher(localWorkVersion, researcher, includeExisting));
                        }
                    }
                }
            }

            return candidateReleases;
        }

        public IEnumerable<CandidateWorkVersion> GetRemoteCandidates(LocalWorkVersion localWorkVersion, IdentificationOverrides idOverrides)
        {
            // TODO handle version override

            // Gets candidate work releases from the metadata server.
            // Will eventually need adding locally if we find a match
            List<Work> remoteWorks;
            var seenCandidates = new HashSet<string>();

            var isbns = localWorkVersion.LocalWorks.Select(x => x.FileTrackInfo.Isbn).Distinct().ToList();
            var asins = localWorkVersion.LocalWorks.Select(x => x.FileTrackInfo.Asin).Distinct().ToList();
            var openAlexIds = localWorkVersion.LocalWorks.Select(x => x.FileTrackInfo.OpenAlexId).Distinct().ToList();
            var dois = localWorkVersion.LocalWorks.Select(x => x.FileTrackInfo.Doi).Distinct().ToList();

            // grab possibilities for all the IDs present
            if (isbns.Count == 1 && isbns[0].IsNotNullOrWhiteSpace())
            {
                _logger.Trace($"Searching by isbn {isbns[0]}");

                try
                {
                    remoteWorks = _workSearchService.SearchByIsbn(isbns[0]);
                }
                catch (MetadataProviderException e)
                {
                    _logger.Info(e, "Skipping ISBN search due to metadata provider error");
                    remoteWorks = new List<Work>();
                }

                foreach (var candidate in ToCandidates(remoteWorks, seenCandidates, idOverrides))
                {
                    yield return candidate;
                }
            }

            if (asins.Count == 1 &&
                asins[0].IsNotNullOrWhiteSpace() &&
                asins[0].Length == 10)
            {
                _logger.Trace($"Searching by asin {asins[0]}");

                try
                {
                    remoteWorks = _workSearchService.SearchByAsin(asins[0]);
                }
                catch (MetadataProviderException e)
                {
                    _logger.Info(e, "Skipping ASIN search due to metadata provider error");
                    remoteWorks = new List<Work>();
                }

                foreach (var candidate in ToCandidates(remoteWorks, seenCandidates, idOverrides))
                {
                    yield return candidate;
                }
            }

            // Files tagged by Scholarr carry the OpenAlex work ID; many papers carry a DOI
            foreach (var (name, ids, search) in new (string, List<string>, Func<string, List<Work>>)[]
            {
                ("OpenAlex ID", openAlexIds, _workSearchService.SearchByOpenAlexId),
                ("DOI", dois, _workSearchService.SearchByDoi)
            })
            {
                if (ids.Count != 1 || ids[0].IsNullOrWhiteSpace())
                {
                    continue;
                }

                _logger.Trace("Searching by {0} {1}", name, ids[0]);

                try
                {
                    remoteWorks = search(ids[0]);
                }
                catch (MetadataProviderException e)
                {
                    _logger.Info(e, "Skipping {0} search due to metadata provider error", name);
                    remoteWorks = new List<Work>();
                }

                foreach (var candidate in ToCandidates(remoteWorks, seenCandidates, idOverrides))
                {
                    yield return candidate;
                }
            }

            // If we got an id result, or any overrides are set, stop
            if (seenCandidates.Any() ||
                idOverrides?.WorkVersion != null ||
                idOverrides?.Work != null ||
                idOverrides?.Researcher != null)
            {
                yield break;
            }

            // fall back to researcher / work name search
            var authorTags = new List<string>();

            if (TrackGroupingService.IsVariousAuthors(localWorkVersion.LocalWorks))
            {
                authorTags.Add("Various Authors");
            }
            else
            {
                // the most common list of authors reported by a file
                var authors = localWorkVersion.LocalWorks.Select(x => x.FileTrackInfo.Authors.Where(a => a.IsNotNullOrWhiteSpace()).ToList())
                    .GroupBy(x => x.ConcatToString())
                    .OrderByDescending(x => x.Count())
                    .First()
                    .First();
                authorTags.AddRange(authors);
            }

            var workTag = localWorkVersion.LocalWorks.MostCommon(x => x.FileTrackInfo.WorkTitle) ?? "";

            // If no valid researcher or work tags, stop
            if (!authorTags.Any() || workTag.IsNullOrWhiteSpace())
            {
                yield break;
            }

            // Search by researcher+work
            foreach (var researcherTag in authorTags)
            {
                try
                {
                    remoteWorks = _workSearchService.SearchForNewWork(workTag, researcherTag);
                }
                catch (MetadataProviderException e)
                {
                    _logger.Info(e, "Skipping researcher/title search due to metadata provider error");
                    remoteWorks = new List<Work>();
                }

                foreach (var candidate in ToCandidates(remoteWorks, seenCandidates, idOverrides))
                {
                    yield return candidate;
                }
            }

            // If we got a researcher/work search result, stop
            if (seenCandidates.Any())
            {
                yield break;
            }

            // Search by just work title
            try
            {
                remoteWorks = _workSearchService.SearchForNewWork(workTag, null);
            }
            catch (MetadataProviderException e)
            {
                _logger.Info(e, "Skipping work title search due to metadata provider error");
                remoteWorks = new List<Work>();
            }

            foreach (var candidate in ToCandidates(remoteWorks, seenCandidates, idOverrides))
            {
                yield return candidate;
            }

            // Search by just researcher
            foreach (var a in authorTags)
            {
                try
                {
                    remoteWorks = _workSearchService.SearchForNewWork(a, null);
                }
                catch (MetadataProviderException e)
                {
                    _logger.Info(e, "Skipping researcher search due to metadata provider error");
                    remoteWorks = new List<Work>();
                }

                foreach (var candidate in ToCandidates(remoteWorks, seenCandidates, idOverrides))
                {
                    yield return candidate;
                }
            }
        }

        private List<CandidateWorkVersion> ToCandidates(IEnumerable<Work> works, HashSet<string> seenCandidates, IdentificationOverrides idOverrides)
        {
            var candidates = new List<CandidateWorkVersion>();

            foreach (var found in works)
            {
                // A file can be matched to a work in the library without adding anything
                var work = _workService.FindById(found.ForeignWorkId) ?? found;

                // We have to make sure various bits and pieces are populated that are normally handled
                // by a database lazy load
                foreach (var workVersion in work.Versions.Value)
                {
                    workVersion.Work = work;

                    if (!seenCandidates.Contains(workVersion.ForeignVersionId) && SatisfiesOverride(workVersion, idOverrides))
                    {
                        seenCandidates.Add(workVersion.ForeignVersionId);
                        candidates.Add(new CandidateWorkVersion
                        {
                            WorkVersion = workVersion,
                            ExistingFiles = new List<WorkFile>()
                        });
                    }
                }
            }

            return candidates;
        }

        private bool SatisfiesOverride(WorkVersion workVersion, IdentificationOverrides idOverride)
        {
            if (idOverride?.WorkVersion != null)
            {
                return workVersion.ForeignVersionId == idOverride.WorkVersion.ForeignVersionId;
            }

            if (idOverride?.Work != null)
            {
                return workVersion.Work.Value.ForeignWorkId == idOverride.Work.ForeignWorkId;
            }

            if (idOverride?.Researcher != null)
            {
                return workVersion.Work.Value.Researcher.Value.ForeignResearcherId == idOverride.Researcher.ForeignResearcherId;
            }

            return true;
        }
    }
}
