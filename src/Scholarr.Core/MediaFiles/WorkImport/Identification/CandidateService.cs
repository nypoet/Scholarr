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
        List<CandidateEdition> GetDbCandidatesFromTags(LocalEdition localEdition, IdentificationOverrides idOverrides, bool includeExisting);
        IEnumerable<CandidateEdition> GetRemoteCandidates(LocalEdition localEdition, IdentificationOverrides idOverrides);
    }

    public class CandidateService : ICandidateService
    {
        private readonly ISearchForNewWork _workSearchService;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IEditionService _editionService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public CandidateService(ISearchForNewWork workSearchService,
                                IResearcherService researcherService,
                                IWorkService workService,
                                IEditionService editionService,
                                IMediaFileService mediaFileService,
                                Logger logger)
        {
            _workSearchService = workSearchService;
            _researcherService = researcherService;
            _workService = workService;
            _editionService = editionService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public List<CandidateEdition> GetDbCandidatesFromTags(LocalEdition localEdition, IdentificationOverrides idOverrides, bool includeExisting)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();

            // Generally researcher, work and release are null.  But if they're not then limit candidates appropriately.
            // We've tried to make sure that tracks are all for a single release.
            List<CandidateEdition> candidateReleases;

            // if we have a Work ID, use that
            Work tagMbidRelease = null;
            List<CandidateEdition> tagCandidate = null;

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
            if (idOverrides?.Edition != null)
            {
                var release = idOverrides.Edition;
                _logger.Debug("Edition {0} was forced", release);
                candidateReleases = GetDbCandidatesByEdition(new List<Edition> { release }, includeExisting);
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
                if (tagMbidRelease?.AuthorMetadataId == idOverrides.Researcher.AuthorMetadataId)
                {
                    candidateReleases = tagCandidate;
                }
                else
                {
                    candidateReleases = GetDbCandidatesByResearcher(localEdition, idOverrides.Researcher, includeExisting);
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
                    candidateReleases = GetDbCandidates(localEdition, includeExisting);
                }
            }

            watch.Stop();
            _logger.Debug($"Getting {candidateReleases.Count} candidates from tags for {localEdition.LocalWorks.Count} tracks took {watch.ElapsedMilliseconds}ms");

            return candidateReleases;
        }

        private List<CandidateEdition> GetDbCandidatesByEdition(List<Edition> editions, bool includeExisting)
        {
            // get the local tracks on disk for each work
            var workFiles = editions.Select(x => x.BookId)
                .Distinct()
                .ToDictionary(id => id, id => includeExisting ? _mediaFileService.GetFilesByWork(id) : new List<WorkFile>());

            return editions.Select(x => new CandidateEdition
            {
                Edition = x,
                ExistingFiles = workFiles[x.BookId]
            }).ToList();
        }

        private List<CandidateEdition> GetDbCandidatesByWork(Work work, bool includeExisting)
        {
            // Sort by most voted so less likely to swap to a random release
            return GetDbCandidatesByEdition(_editionService.GetEditionsByWork(work.Id)
                                            .OrderByDescending(x => x.Ratings.Popularity)
                                            .ToList(), includeExisting);
        }

        private List<CandidateEdition> GetDbCandidatesByResearcher(LocalEdition localEdition, Researcher researcher, bool includeExisting)
        {
            _logger.Trace("Getting candidates for {0}", researcher);
            var candidateReleases = new List<CandidateEdition>();

            var workTag = localEdition.LocalWorks.MostCommon(x => x.FileTrackInfo.BookTitle) ?? "";
            if (workTag.IsNotNullOrWhiteSpace())
            {
                var possibleWorks = _workService.GetCandidates(researcher.AuthorMetadataId, workTag);
                foreach (var work in possibleWorks)
                {
                    candidateReleases.AddRange(GetDbCandidatesByWork(work, includeExisting));
                }

                var possibleEditions = _editionService.GetCandidates(researcher.AuthorMetadataId, workTag);
                candidateReleases.AddRange(GetDbCandidatesByEdition(possibleEditions, includeExisting));
            }

            return candidateReleases;
        }

        private List<CandidateEdition> GetDbCandidates(LocalEdition localEdition, bool includeExisting)
        {
            // most general version, nothing has been specified.
            // get all plausible researchers, then all plausible works, then get releases for each of these.
            var candidateReleases = new List<CandidateEdition>();

            // check if it looks like VA.
            if (TrackGroupingService.IsVariousAuthors(localEdition.LocalWorks))
            {
                var va = _researcherService.FindById(DistanceCalculator.VariousAuthorIds[0]);
                if (va != null)
                {
                    candidateReleases.AddRange(GetDbCandidatesByResearcher(localEdition, va, includeExisting));
                }
            }

            var authorTags = localEdition.LocalWorks.MostCommon(x => x.FileTrackInfo.Authors) ?? new List<string>();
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
                            candidateReleases.AddRange(GetDbCandidatesByResearcher(localEdition, researcher, includeExisting));
                        }
                    }
                }
            }

            return candidateReleases;
        }

        public IEnumerable<CandidateEdition> GetRemoteCandidates(LocalEdition localEdition, IdentificationOverrides idOverrides)
        {
            // TODO handle edition override

            // Gets candidate work releases from the metadata server.
            // Will eventually need adding locally if we find a match
            List<Work> remoteWorks;
            var seenCandidates = new HashSet<string>();

            var isbns = localEdition.LocalWorks.Select(x => x.FileTrackInfo.Isbn).Distinct().ToList();
            var asins = localEdition.LocalWorks.Select(x => x.FileTrackInfo.Asin).Distinct().ToList();
            var openAlexIds = localEdition.LocalWorks.Select(x => x.FileTrackInfo.OpenAlexId).Distinct().ToList();
            var dois = localEdition.LocalWorks.Select(x => x.FileTrackInfo.Doi).Distinct().ToList();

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
                idOverrides?.Edition != null ||
                idOverrides?.Work != null ||
                idOverrides?.Researcher != null)
            {
                yield break;
            }

            // fall back to researcher / work name search
            var authorTags = new List<string>();

            if (TrackGroupingService.IsVariousAuthors(localEdition.LocalWorks))
            {
                authorTags.Add("Various Authors");
            }
            else
            {
                // the most common list of authors reported by a file
                var authors = localEdition.LocalWorks.Select(x => x.FileTrackInfo.Authors.Where(a => a.IsNotNullOrWhiteSpace()).ToList())
                    .GroupBy(x => x.ConcatToString())
                    .OrderByDescending(x => x.Count())
                    .First()
                    .First();
                authorTags.AddRange(authors);
            }

            var workTag = localEdition.LocalWorks.MostCommon(x => x.FileTrackInfo.BookTitle) ?? "";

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
                    _logger.Info(e, "Skipping author/title search due to metadata provider error");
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
                _logger.Info(e, "Skipping book title search due to metadata provider error");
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
                    _logger.Info(e, "Skipping author search due to metadata provider error");
                    remoteWorks = new List<Work>();
                }

                foreach (var candidate in ToCandidates(remoteWorks, seenCandidates, idOverrides))
                {
                    yield return candidate;
                }
            }
        }

        private List<CandidateEdition> ToCandidates(IEnumerable<Work> works, HashSet<string> seenCandidates, IdentificationOverrides idOverrides)
        {
            var candidates = new List<CandidateEdition>();

            foreach (var work in works)
            {
                // We have to make sure various bits and pieces are populated that are normally handled
                // by a database lazy load
                foreach (var edition in work.Editions.Value)
                {
                    edition.Work = work;

                    if (!seenCandidates.Contains(edition.ForeignEditionId) && SatisfiesOverride(edition, idOverrides))
                    {
                        seenCandidates.Add(edition.ForeignEditionId);
                        candidates.Add(new CandidateEdition
                        {
                            Edition = edition,
                            ExistingFiles = new List<WorkFile>()
                        });
                    }
                }
            }

            return candidates;
        }

        private bool SatisfiesOverride(Edition edition, IdentificationOverrides idOverride)
        {
            if (idOverride?.Edition != null)
            {
                return edition.ForeignEditionId == idOverride.Edition.ForeignEditionId;
            }

            if (idOverride?.Work != null)
            {
                return edition.Work.Value.ForeignBookId == idOverride.Work.ForeignBookId;
            }

            if (idOverride?.Researcher != null)
            {
                return edition.Work.Value.Researcher.Value.ForeignAuthorId == idOverride.Researcher.ForeignAuthorId;
            }

            return true;
        }
    }
}
