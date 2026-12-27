using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MetadataSource.Merge;
using Scholarr.Core.Parser;

namespace Scholarr.Core.MetadataSource.OpenAlex
{
    // Scholarr's metadata provider. Without an OpenAlex key it makes no requests: searches return
    // nothing and lookups throw MetadataProviderException, which refresh treats as a temporary
    // failure, so nothing in the library is deleted.
    public class OpenAlexProvider : IProvideResearcherInfo, IProvideWorkInfo, ISearchForNewResearcher, ISearchForNewWork, ISearchForNewEntity
    {
        public const string NotConfiguredMessage = "No OpenAlex API key is configured";

        // A researcher's works are fetched 200 a page; stop here so very prolific people
        // do not use up the daily budget. The most recent works come first.
        public const int MaxWorksPerResearcher = 2000;

        private static readonly Regex OrcidRegex = new (@"^(?:https?://orcid\.org/|orcid:)?(\d{4}-\d{4}-\d{4}-\d{3}[\dX])$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ResearcherIdRegex = new (@"^(?:https://openalex\.org/|openalex:)?(A\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex DoiRegex = new (@"^(?:https?://(?:dx\.)?doi\.org/|doi:)?(10\.\d{4,9}/\S+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex WorkIdRegex = new (@"^(?:https://openalex\.org/|openalex:)?(W\d+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly IOpenAlexProxy _proxy;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IResearcherService _researcherService;
        private readonly IMetadataMergeService _mergeService;
        private readonly IMergedWorks _mergedWorks;
        private readonly Logger _logger;

        public OpenAlexProvider(IOpenAlexProxy proxy, IConfigFileProvider configFileProvider, IResearcherService researcherService, IMetadataMergeService mergeService, IMergedWorks mergedWorks, Logger logger)
        {
            _proxy = proxy;
            _configFileProvider = configFileProvider;
            _researcherService = researcherService;
            _mergeService = mergeService;
            _mergedWorks = mergedWorks;
            _logger = logger;
        }

        private bool Configured => _configFileProvider.OpenAlexApiKey.IsNotNullOrWhiteSpace();

        public Researcher GetResearcherInfo(string scholarrId, bool useCache = true)
        {
            EnsureConfigured();

            var resource = _proxy.GetResearcher(scholarrId) ?? throw new ResearcherNotFoundException(scholarrId);
            var works = new List<WorkResource>();
            var cursor = "*";

            while (cursor != null && works.Count < MaxWorksPerResearcher)
            {
                var page = _proxy.GetWorksByResearcher(resource.Id, cursor);
                works.AddRange(page.Results ?? new List<WorkResource>());
                cursor = page.Results?.Count > 0 ? page.Meta?.NextCursor : null;
            }

            if (works.Count >= MaxWorksPerResearcher)
            {
                _logger.Info("{0} has more than {1} works; keeping the first {1}", resource.DisplayName, MaxWorksPerResearcher);
            }

            var researcher = OpenAlexMapper.MapResearcher(resource, works.Take(MaxWorksPerResearcher));
            _mergedWorks.Apply(researcher.Works.Value, FetchWork);
            _mergeService.ApplySaved(researcher.Works.Value);

            return researcher;
        }

        // OpenAlex has no change feed. Null (not an empty set) tells the scheduled refresh to
        // decide per researcher whether a refresh is due.
        public HashSet<string> GetChangedResearchers(DateTime startTime)
        {
            return null;
        }

        // Item1 is the researcher the work belongs to: the first of its authors already in the
        // library, otherwise its first author
        public Tuple<string, Work, List<ResearcherMetadata>> GetWorkInfo(string id)
        {
            EnsureConfigured();

            var record = _proxy.GetWork(id) ?? throw new WorkNotFoundException(id);
            var authors = Researchers(record);

            if (!authors.Any())
            {
                throw new WorkNotFoundException(id, "OpenAlex lists no authors for work {0}", id);
            }

            var owner = Owner(authors);
            var work = OpenAlexMapper.MapWork(record);
            work.ResearcherMetadata = owner;
            _mergedWorks.Apply(new List<Work> { work }, FetchWork);
            _mergeService.ApplySaved(new[] { work });

            return Tuple.Create(owner.ForeignResearcherId, work, authors);
        }

        public List<Researcher> SearchForNewResearcher(string title)
        {
            if (!Configured || title.IsNullOrWhiteSpace())
            {
                return new List<Researcher>();
            }

            var term = title.Trim();
            var orcid = OrcidRegex.Match(term);
            var researcherId = ResearcherIdRegex.Match(term);

            var found = orcid.Success ? Single(_proxy.GetResearcher("orcid:" + orcid.Groups[1].Value.ToUpperInvariant()))
                : researcherId.Success ? Single(_proxy.GetResearcher(researcherId.Groups[1].Value.ToUpperInvariant()))
                : _proxy.SearchResearchers(term);

            return found.Select(a => OpenAlexMapper.MapResearcher(a, null)).ToList();
        }

        public List<Work> SearchForNewWork(string title, string researcher, bool getAllWorkVersions = true)
        {
            if (!Configured || title.IsNullOrWhiteSpace())
            {
                return new List<Work>();
            }

            var term = title.Trim();
            var doi = DoiRegex.Match(term);
            var workId = WorkIdRegex.Match(term);

            var found = doi.Success ? Single(_proxy.GetWork("doi:" + doi.Groups[1].Value.ToLowerInvariant()))
                : workId.Success ? Single(_proxy.GetWork(workId.Groups[1].Value.ToUpperInvariant()))
                : _proxy.SearchWorks(researcher.IsNotNullOrWhiteSpace() ? $"{term} {researcher.Trim()}" : term);

            return found.Select(PublishedWork).DistinctBy(w => w.Id).Select(MapSearchResult).Where(b => b != null).ToList();
        }

        public List<Work> SearchByIsbn(string isbn)
        {
            return new List<Work>();
        }

        public List<Work> SearchByAsin(string asin)
        {
            return new List<Work>();
        }

        // Used to match files tagged with a DOI or OpenAlex ID; anything else finds nothing
        public List<Work> SearchByDoi(string doi)
        {
            return doi.IsNotNullOrWhiteSpace() && DoiRegex.IsMatch(doi.Trim()) ? SearchForNewWork(doi, null) : new List<Work>();
        }

        public List<Work> SearchByOpenAlexId(string workId)
        {
            return workId.IsNotNullOrWhiteSpace() && WorkIdRegex.IsMatch(workId.Trim()) ? SearchForNewWork(workId, null) : new List<Work>();
        }

        // An ORCID or researcher ID finds a researcher, a DOI or work ID finds a work,
        // anything else searches both
        public List<object> SearchForNewEntity(string title)
        {
            if (!Configured || title.IsNullOrWhiteSpace())
            {
                return new List<object>();
            }

            var term = title.Trim();

            if (OrcidRegex.IsMatch(term) || ResearcherIdRegex.IsMatch(term))
            {
                return SearchForNewResearcher(term).Cast<object>().ToList();
            }

            if (DoiRegex.IsMatch(term) || WorkIdRegex.IsMatch(term))
            {
                return SearchForNewWork(term, null).Cast<object>().ToList();
            }

            return SearchForNewResearcher(term).Cast<object>().Concat(SearchForNewWork(term, null)).ToList();
        }

        private Work FetchWork(string id)
        {
            var work = _proxy.GetWork(id);

            return work == null ? null : OpenAlexMapper.MapWork(work);
        }

        // A preprint merged into its published paper is found as that paper (#100)
        private WorkResource PublishedWork(WorkResource work)
        {
            var published = _mergedWorks.PublishedWork(OpenAlexProxy.ShortId(work.Id));

            return published == null ? work : _proxy.GetWork(published.ForeignWorkId) ?? work;
        }

        private void EnsureConfigured()
        {
            if (!Configured)
            {
                throw new MetadataProviderException(NotConfiguredMessage);
            }
        }

        private static List<T> Single<T>(T item)
        {
            return item == null ? new List<T>() : new List<T> { item };
        }

        private static List<ResearcherMetadata> Researchers(WorkResource work)
        {
            return (work.Authorships ?? new List<AuthorshipResource>())
                .Where(a => a.Author?.Id != null)
                .Select(a => OpenAlexMapper.MapResearcherMetadata(new AuthorResource { Id = a.Author.Id, DisplayName = a.Author.DisplayName, Orcid = a.Author.Orcid }))
                .ToList();
        }

        // The researcher a work is filed under: the first of its authors already in the library,
        // otherwise its first author
        private ResearcherMetadata Owner(List<ResearcherMetadata> authors)
        {
            return authors.FirstOrDefault(a => _researcherService.FindById(a.ForeignResearcherId) != null) ?? authors.FirstOrDefault();
        }

        // Search results show the work under the researcher it would be filed under, so adding one
        // can save it as it is; works without authors are left out
        private Work MapSearchResult(WorkResource record)
        {
            var metadata = Owner(Researchers(record));

            if (metadata == null)
            {
                return null;
            }

            var work = OpenAlexMapper.MapWork(record);
            work.ResearcherMetadata = metadata;
            work.Researcher = new Researcher { Metadata = metadata, CleanName = metadata.Name.CleanResearcherName() };

            return work;
        }
    }
}
