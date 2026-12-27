using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Indexers;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.IndexerSearch
{
    public interface ISearchForReleases
    {
        Task<List<DownloadDecision>> WorkSearch(int workId, bool missingOnly, bool userInvokedSearch, bool interactiveSearch);
        Task<List<DownloadDecision>> ResearcherSearch(int researcherId, bool missingOnly, bool userInvokedSearch, bool interactiveSearch);
    }

    public class ReleaseSearchService : ISearchForReleases
    {
        private readonly IIndexerFactory _indexerFactory;
        private readonly IWorkService _workService;
        private readonly IResearcherService _researcherService;
        private readonly IMakeDownloadDecision _makeDownloadDecision;
        private readonly Logger _logger;

        public ReleaseSearchService(IIndexerFactory indexerFactory,
                                IWorkService workService,
                                IResearcherService researcherService,
                                IMakeDownloadDecision makeDownloadDecision,
                                Logger logger)
        {
            _indexerFactory = indexerFactory;
            _workService = workService;
            _researcherService = researcherService;
            _makeDownloadDecision = makeDownloadDecision;
            _logger = logger;
        }

        public async Task<List<DownloadDecision>> WorkSearch(int workId, bool missingOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            var work = _workService.GetWork(workId);

            var decisions = await WorkSearch(work, missingOnly, userInvokedSearch, interactiveSearch);
            downloadDecisions.AddRange(decisions);

            return DeDupeDecisions(downloadDecisions);
        }

        public async Task<List<DownloadDecision>> ResearcherSearch(int researcherId, bool missingOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            var researcher = _researcherService.GetResearcher(researcherId);

            var decisions = await ResearcherSearch(researcher, missingOnly, userInvokedSearch, interactiveSearch);
            downloadDecisions.AddRange(decisions);

            return DeDupeDecisions(downloadDecisions);
        }

        public async Task<List<DownloadDecision>> ResearcherSearch(Researcher researcher, bool missingOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var works = _workService.GetLinkedWorks(researcher.Id).Where(a => a.Monitored).ToLookup(b => b.ResearcherMetadataId);
            var decisions = await ResearcherSearch(researcher, works[researcher.ResearcherMetadataId].ToList(), userInvokedSearch, interactiveSearch);

            // Works shared with another home researcher are searched as theirs, so that their
            // quality profile, tags and folder apply (#92)
            foreach (var shared in works.Where(g => g.Key != researcher.ResearcherMetadataId))
            {
                var home = _researcherService.GetResearcherByMetadataId(shared.Key);

                if (home != null)
                {
                    decisions.AddRange(await ResearcherSearch(home, shared.ToList(), userInvokedSearch, interactiveSearch));
                }
            }

            return decisions;
        }

        private async Task<List<DownloadDecision>> ResearcherSearch(Researcher researcher, List<Work> works, bool userInvokedSearch, bool interactiveSearch)
        {
            var searchSpec = Get<ResearcherSearchCriteria>(researcher, works, userInvokedSearch, interactiveSearch);

            return await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
        }

        public async Task<List<DownloadDecision>> WorkSearch(Work work, bool missingOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var researcher = _researcherService.GetResearcher(work.ResearcherId);

            var searchSpec = Get<WorkSearchCriteria>(researcher, new List<Work> { work }, userInvokedSearch, interactiveSearch);

            searchSpec.WorkTitle = work.Versions.Value.SingleOrDefault(x => x.Monitored).Title;

            // searchSpec.BookIsbn = book.Isbn13;
            if (work.ReleaseDate.HasValue)
            {
                searchSpec.WorkYear = work.ReleaseDate.Value.Year;
            }

            return await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec);
        }

        private TSpec Get<TSpec>(Researcher researcher, List<Work> works, bool userInvokedSearch, bool interactiveSearch)
            where TSpec : SearchCriteriaBase, new()
        {
            var spec = new TSpec();

            spec.Works = works;
            spec.Researcher = researcher;
            spec.UserInvokedSearch = userInvokedSearch;
            spec.InteractiveSearch = interactiveSearch;

            return spec;
        }

        private async Task<List<DownloadDecision>> Dispatch(Func<IIndexer, Task<IList<ReleaseInfo>>> searchAction, SearchCriteriaBase criteriaBase)
        {
            var indexers = criteriaBase.InteractiveSearch ?
                _indexerFactory.InteractiveSearchEnabled() :
                _indexerFactory.AutomaticSearchEnabled();

            // Filter indexers to untagged indexers and indexers with intersecting tags
            indexers = indexers.Where(i => i.Definition.Tags.Empty() || i.Definition.Tags.Intersect(criteriaBase.Researcher.Tags).Any()).ToList();

            _logger.ProgressInfo("Searching indexers for {0}. {1} active indexers", criteriaBase, indexers.Count);

            var tasks = indexers.Select(indexer => DispatchIndexer(searchAction, indexer, criteriaBase));

            var batch = await Task.WhenAll(tasks);

            var reports = batch.SelectMany(x => x).ToList();

            _logger.ProgressDebug("Total of {0} reports were found for {1} from {2} indexers", reports.Count, criteriaBase, indexers.Count);

            // Update the last search time for all albums if at least 1 indexer was searched.
            if (indexers.Any())
            {
                var lastSearchTime = DateTime.UtcNow;
                _logger.Debug("Setting last search time to: {0}", lastSearchTime);

                criteriaBase.Works.ForEach(a => a.LastSearchTime = lastSearchTime);
                _workService.UpdateLastSearchTime(criteriaBase.Works);
            }

            return _makeDownloadDecision.GetSearchDecision(reports, criteriaBase).ToList();
        }

        private async Task<IList<ReleaseInfo>> DispatchIndexer(Func<IIndexer, Task<IList<ReleaseInfo>>> searchAction, IIndexer indexer, SearchCriteriaBase criteriaBase)
        {
            try
            {
                return await searchAction(indexer);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error while searching for {0}", criteriaBase);
            }

            return Array.Empty<ReleaseInfo>();
        }

        private List<DownloadDecision> DeDupeDecisions(List<DownloadDecision> decisions)
        {
            // De-dupe reports by guid so duplicate results aren't returned. Pick the one with the least rejections and higher indexer priority.
            return decisions.GroupBy(d => d.RemoteWork.Release.Guid)
                .Select(d => d.OrderBy(v => v.Rejections.Count()).ThenBy(v => v.RemoteWork?.Release?.IndexerPriority ?? IndexerDefinition.DefaultPriority).First())
                .ToList();
        }
    }
}
