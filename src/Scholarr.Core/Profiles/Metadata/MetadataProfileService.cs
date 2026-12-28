using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.ImportLists;
using Scholarr.Core.Lifecycle;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Profiles.Releases;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.Profiles.Metadata
{
    public interface IMetadataProfileService
    {
        MetadataProfile Add(MetadataProfile profile);
        void Update(MetadataProfile profile);
        void Delete(int id);
        List<MetadataProfile> All();
        MetadataProfile Get(int id);
        bool Exists(int id);
        List<Work> FilterWorks(Researcher input, int profileId);
    }

    public class MetadataProfileService : IMetadataProfileService, IHandle<ApplicationStartedEvent>
    {
        public const string NONE_PROFILE_NAME = "None";
        public const double NONE_PROFILE_MIN_POPULARITY = 1e10;

        // Records that are not research output; migration 042 sets the same list
        public static readonly List<string> DefaultSkipWorkTypes = new () { "erratum", "retraction", "paratext", "peer-review", "grant", "supplementary-materials", "libguides" };

        private readonly IMetadataProfileRepository _profileRepository;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IImportListFactory _importListFactory;
        private readonly IRootFolderService _rootFolderService;
        private readonly ITermMatcherService _termMatcherService;
        private readonly Logger _logger;

        public MetadataProfileService(IMetadataProfileRepository profileRepository,
                                      IResearcherService researcherService,
                                      IWorkService workService,
                                      IWorkVersionService workVersionService,
                                      IMediaFileService mediaFileService,
                                      IImportListFactory importListFactory,
                                      IRootFolderService rootFolderService,
                                      ITermMatcherService termMatcherService,
                                      Logger logger)
        {
            _profileRepository = profileRepository;
            _researcherService = researcherService;
            _workService = workService;
            _workVersionService = workVersionService;
            _mediaFileService = mediaFileService;
            _importListFactory = importListFactory;
            _rootFolderService = rootFolderService;
            _termMatcherService = termMatcherService;
            _logger = logger;
        }

        public MetadataProfile Add(MetadataProfile profile)
        {
            return _profileRepository.Insert(profile);
        }

        public void Update(MetadataProfile profile)
        {
            if (profile.Name == NONE_PROFILE_NAME)
            {
                throw new InvalidOperationException("Not permitted to alter None metadata profile");
            }

            _profileRepository.Update(profile);
        }

        public void Delete(int id)
        {
            var profile = _profileRepository.Get(id);

            if (profile.Name == NONE_PROFILE_NAME ||
                _researcherService.GetAllResearchers().Any(c => c.MetadataProfileId == id) ||
                _importListFactory.All().Any(c => c.MetadataProfileId == id) ||
                _rootFolderService.All().Any(c => c.DefaultMetadataProfileId == id))
            {
                throw new MetadataProfileInUseException(profile.Name);
            }

            _profileRepository.Delete(id);
        }

        public List<MetadataProfile> All()
        {
            return _profileRepository.All().ToList();
        }

        public MetadataProfile Get(int id)
        {
            return _profileRepository.Get(id);
        }

        public bool Exists(int id)
        {
            return _profileRepository.Exists(id);
        }

        public List<Work> FilterWorks(Researcher input, int profileId)
        {
            var dbResearcher = _researcherService.FindById(input.ForeignResearcherId);

            var localWorks = new List<Work>();
            if (dbResearcher != null)
            {
                localWorks = _workService.GetWorksByResearcherMetadataId(dbResearcher.ResearcherMetadataId);
                var versionsByWork = _workVersionService.GetWorkVersionsByResearcher(dbResearcher.Id).GroupBy(x => x.WorkId).ToDictionary(x => x.Key, y => y.ToList());

                foreach (var work in localWorks)
                {
                    if (versionsByWork.TryGetValue(work.Id, out var workVersions))
                    {
                        work.Versions = workVersions;
                    }
                    else
                    {
                        work.Versions = new List<WorkVersion>();
                    }
                }
            }

            var localFiles = _mediaFileService.GetFilesByResearcher(dbResearcher?.Id ?? 0);

            return FilterWorks(input.Works.Value, localWorks, localFiles, profileId);
        }

        private List<Work> FilterWorks(IEnumerable<Work> remoteWorks, List<Work> localWorks, List<WorkFile> localFiles, int metadataProfileId)
        {
            var profile = Get(metadataProfileId);

            _logger.Trace($"Filtering:\n{remoteWorks.Select(x => x.ToString()).Join("\n")}");

            var hash = new HashSet<Work>(remoteWorks);

            // The profile only decides whether a newly found work is added (#45): works already in
            // the library are never removed by it. Readarr removed them unless added by hand or with a file.
            var localHash = new HashSet<string>(localWorks.Select(x => x.ForeignWorkId));
            localHash.UnionWith(localFiles.Select(x => x.WorkVersion.Value.Work.Value.ForeignWorkId));

            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, (x, p) => p.MinPopularity != NONE_PROFILE_MIN_POPULARITY, "the profile adds no works");
            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, (x, p) => !p.SkipMissingDate || x.ReleaseDate.HasValue, "release date is missing");
            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, WorkAllowedByYear, "publication year is outside the profile's years");
            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, WorkAllowedByCitations, "minimum citations not met");
            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, (x, p) => !p.Ignored.Any(i => MatchesTerms(x.Title, i)), "contains ignored terms");
            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, (x, p) => x.WorkType == null || p.SkipWorkTypes == null || !p.SkipWorkTypes.Contains(x.WorkType, StringComparer.OrdinalIgnoreCase), "work type is skipped");

            foreach (var work in hash)
            {
                var localWorkVersions = localWorks.SingleOrDefault(x => x.ForeignWorkId == work.ForeignWorkId)?.Versions.Value ?? new List<WorkVersion>();

                work.Versions = FilterWorkVersions(work.Versions.Value, localWorkVersions, localFiles, profile);
            }

            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, (x, p) => x.Versions.Value.Any(e => e.PageCount > p.MinPages) || x.Versions.Value.All(e => e.PageCount == 0), "minimum page count not met");
            FilterByPredicate(hash, x => x.ForeignWorkId, localHash, profile, (x, p) => x.Versions.Value.Any(), "all versions filtered out");

            return hash.ToList();
        }

        private List<WorkVersion> FilterWorkVersions(IEnumerable<WorkVersion> workVersions, List<WorkVersion> localWorkVersions, List<WorkFile> localFiles, MetadataProfile profile)
        {
            var allowedLanguages = profile.AllowedLanguages.IsNotNullOrWhiteSpace() ? new HashSet<string>(profile.AllowedLanguages.Trim(',').Split(',').Select(x => x.CanonicalizeLanguage())) : new HashSet<string>();

            var hash = new HashSet<WorkVersion>(workVersions);

            var localHash = new HashSet<string>(localWorkVersions.Where(x => x.ManualAdd).Select(x => x.ForeignVersionId));
            localHash.UnionWith(localFiles.Select(x => x.WorkVersion.Value.ForeignVersionId));

            FilterByPredicate(hash, x => x.ForeignVersionId, localHash, profile, (x, p) => !allowedLanguages.Any() || allowedLanguages.Contains(x.Language?.CanonicalizeLanguage()), "version language not allowed");
            FilterByPredicate(hash, x => x.ForeignVersionId, localHash, profile, (x, p) => !p.Ignored.Any(i => MatchesTerms(x.Title, i)), "contains ignored terms");

            return hash.ToList();
        }

        private void FilterByPredicate<T>(HashSet<T> remoteItems, Func<T, string> getId, HashSet<string> localItems, MetadataProfile profile, Func<T, MetadataProfile, bool> workAllowed, string message)
        {
            var filtered = new HashSet<T>(remoteItems.Where(x => !workAllowed(x, profile) && !localItems.Contains(getId(x))));
            if (filtered.Any())
            {
                _logger.Trace($"Skipping {filtered.Count} {typeof(T).Name} because {message}:\n{filtered.ConcatToString(x => x.ToString(), "\n")}");
                remoteItems.RemoveWhere(x => filtered.Contains(x));
            }
        }

        private static bool WorkAllowedByYear(Work b, MetadataProfile p)
        {
            if (!b.ReleaseDate.HasValue)
            {
                return true;
            }

            var year = b.ReleaseDate.Value.Year;

            return (!p.MinYear.HasValue || year >= p.MinYear.Value) && (!p.MaxYear.HasValue || year <= p.MaxYear.Value);
        }

        // Undated works can't be shown to be recent, so the minimum applies to them
        private static bool WorkAllowedByCitations(Work b, MetadataProfile p)
        {
            if (p.MinCitations <= 0 || b.CitationCount >= p.MinCitations)
            {
                return true;
            }

            return b.ReleaseDate.HasValue && b.ReleaseDate.Value > DateTime.UtcNow.AddYears(-p.CitationGraceYears);
        }

        private bool MatchesTerms(string value, string terms)
        {
            if (terms.IsNullOrWhiteSpace() || value.IsNullOrWhiteSpace())
            {
                return false;
            }

            var split = terms.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            var foundTerms = ContainsAny(split, value);

            return foundTerms.Any();
        }

        private List<string> ContainsAny(List<string> terms, string title)
        {
            return terms.Where(t => _termMatcherService.IsMatch(t, title)).ToList();
        }

        public void Handle(ApplicationStartedEvent message)
        {
            var profiles = All();

            // Name is a unique property
            var emptyProfile = profiles.FirstOrDefault(x => x.Name == NONE_PROFILE_NAME);

            // make sure empty profile exists and is actually empty
            // TODO: reinstate
            if (emptyProfile != null &&
                emptyProfile.MinPopularity == NONE_PROFILE_MIN_POPULARITY)
            {
                return;
            }

            if (!profiles.Any())
            {
                _logger.Info("Setting up standard metadata profile");

                // Every language is kept; the year and citation limits are off.
                Add(new MetadataProfile
                {
                    Name = "Standard",
                    MinPopularity = 0,
                    SkipMissingDate = true,
                    AllowedLanguages = string.Empty,
                    SkipWorkTypes = DefaultSkipWorkTypes.ToList()
                });
            }

            if (emptyProfile != null)
            {
                // emptyProfile is not the correct empty profile - move it out of the way
                _logger.Info($"Renaming non-empty metadata profile {emptyProfile.Name}");

                var names = profiles.Select(x => x.Name).ToList();

                var i = 1;
                emptyProfile.Name = $"{NONE_PROFILE_NAME}.{i}";

                while (names.Contains(emptyProfile.Name))
                {
                    i++;
                }

                _profileRepository.Update(emptyProfile);
            }

            _logger.Info("Setting up empty metadata profile");

            Add(new MetadataProfile
            {
                Name = NONE_PROFILE_NAME,
                MinPopularity = NONE_PROFILE_MIN_POPULARITY
            });
        }
    }
}
