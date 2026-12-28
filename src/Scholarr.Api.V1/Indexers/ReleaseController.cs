using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using NLog;
using Scholarr.Common.Cache;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Exceptions;
using Scholarr.Core.Indexers;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Validation;
using Scholarr.Http;
using HttpStatusCode = System.Net.HttpStatusCode;

namespace Scholarr.Api.V1.Indexers
{
    [V1ApiController]
    public class ReleaseController : ReleaseControllerBase
    {
        private readonly IFetchAndParseRss _rssFetcherAndParser;
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IMakeDownloadDecision _downloadDecisionMaker;
        private readonly IPrioritizeDownloadDecision _prioritizeDownloadDecision;
        private readonly IDownloadService _downloadService;
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IParsingService _parsingService;
        private readonly Logger _logger;

        private readonly ICached<RemoteWork> _remoteWorkCache;

        public ReleaseController(IFetchAndParseRss rssFetcherAndParser,
                             ISearchForReleases releaseSearchService,
                             IMakeDownloadDecision downloadDecisionMaker,
                             IPrioritizeDownloadDecision prioritizeDownloadDecision,
                             IDownloadService downloadService,
                             IResearcherService researcherService,
                             IWorkService workService,
                             IParsingService parsingService,
                             ICacheManager cacheManager,
                             Logger logger)
        {
            _rssFetcherAndParser = rssFetcherAndParser;
            _releaseSearchService = releaseSearchService;
            _downloadDecisionMaker = downloadDecisionMaker;
            _prioritizeDownloadDecision = prioritizeDownloadDecision;
            _downloadService = downloadService;
            _researcherService = researcherService;
            _workService = workService;
            _parsingService = parsingService;
            _logger = logger;

            PostValidator.RuleFor(s => s.IndexerId).ValidId();
            PostValidator.RuleFor(s => s.Guid).NotEmpty();

            _remoteWorkCache = cacheManager.GetCache<RemoteWork>(GetType(), "remoteBooks");
        }

        [HttpPost]
        public async Task<ActionResult<ReleaseResource>> DownloadRelease(ReleaseResource release)
        {
            ValidateResource(release);

            var remoteWork = _remoteWorkCache.Find(GetCacheKey(release));

            if (remoteWork == null)
            {
                _logger.Debug("Couldn't find requested release in cache, cache timeout probably expired.");

                throw new ScholarrClientException(HttpStatusCode.NotFound, "Couldn't find requested release in cache, try searching again");
            }

            try
            {
                if (remoteWork.Researcher == null)
                {
                    if (release.BookId.HasValue)
                    {
                        var work = _workService.GetWork(release.BookId.Value);

                        remoteWork.Researcher = _researcherService.GetResearcher(work.ResearcherId);
                        remoteWork.Works = new List<Work> { work };
                    }
                    else if (release.AuthorId.HasValue)
                    {
                        var researcher = _researcherService.GetResearcher(release.AuthorId.Value);
                        var works = _parsingService.GetWorks(remoteWork.ParsedWorkInfo, researcher);

                        if (works.Empty())
                        {
                            throw new ScholarrClientException(HttpStatusCode.NotFound, "Unable to parse works in the release");
                        }

                        remoteWork.Researcher = researcher;
                        remoteWork.Works = works;
                    }
                    else
                    {
                        throw new ScholarrClientException(HttpStatusCode.NotFound, "Unable to find matching researcher and works");
                    }
                }
                else if (remoteWork.Works.Empty())
                {
                    var works = _parsingService.GetWorks(remoteWork.ParsedWorkInfo, remoteWork.Researcher);

                    if (works.Empty() && release.BookId.HasValue)
                    {
                        var work = _workService.GetWork(release.BookId.Value);

                        works = new List<Work> { work };
                    }

                    remoteWork.Works = works;
                }

                if (remoteWork.Works.Empty())
                {
                    throw new ScholarrClientException(HttpStatusCode.NotFound, "Unable to parse works in the release");
                }

                await _downloadService.DownloadReport(remoteWork, release.DownloadClientId);
            }
            catch (ReleaseDownloadException ex)
            {
                _logger.Error(ex, "Getting release from indexer failed");
                throw new ScholarrClientException(HttpStatusCode.Conflict, "Getting release from indexer failed");
            }

            return Ok(release);
        }

        [HttpGet]
        public async Task<List<ReleaseResource>> GetReleases(int? bookId, int? authorId)
        {
            if (bookId.HasValue)
            {
                return await GetWorkReleases(int.Parse(Request.Query["bookId"]));
            }

            if (authorId.HasValue)
            {
                return await GetResearcherReleases(int.Parse(Request.Query["authorId"]));
            }

            return await GetRss();
        }

        private async Task<List<ReleaseResource>> GetWorkReleases(int workId)
        {
            try
            {
                var decisions = await _releaseSearchService.WorkSearch(workId, true, true, true);
                var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);

                return MapDecisions(prioritizedDecisions);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Work search failed");
                throw new ScholarrClientException(HttpStatusCode.InternalServerError, ex.Message);
            }
        }

        private async Task<List<ReleaseResource>> GetResearcherReleases(int researcherId)
        {
            try
            {
                var decisions = await _releaseSearchService.ResearcherSearch(researcherId, false, true, true);
                var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);

                return MapDecisions(prioritizedDecisions);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Researcher search failed");
                throw new ScholarrClientException(HttpStatusCode.InternalServerError, ex.Message);
            }
        }

        private async Task<List<ReleaseResource>> GetRss()
        {
            var reports = await _rssFetcherAndParser.Fetch();
            var decisions = _downloadDecisionMaker.GetRssDecision(reports);
            var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);

            return MapDecisions(prioritizedDecisions);
        }

        protected override ReleaseResource MapDecision(DownloadDecision decision, int initialWeight)
        {
            var resource = base.MapDecision(decision, initialWeight);
            _remoteWorkCache.Set(GetCacheKey(resource), decision.RemoteWork, TimeSpan.FromMinutes(30));

            return resource;
        }

        private string GetCacheKey(ReleaseResource resource)
        {
            return string.Concat(resource.IndexerId, "_", resource.Guid);
        }
    }
}
