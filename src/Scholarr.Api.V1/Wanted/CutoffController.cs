using Microsoft.AspNetCore.Mvc;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.MediaCover;
using Scholarr.Core.ResearcherStats;
using Scholarr.Http;
using Scholarr.Http.Extensions;
using Scholarr.SignalR;

namespace Scholarr.Api.V1.Wanted
{
    [V1ApiController("wanted/cutoff")]
    public class CutoffController : BookControllerWithSignalR
    {
        private readonly IWorkCutoffService _workCutoffService;

        public CutoffController(IWorkCutoffService workCutoffService,
                            IWorkService workService,
                            ICollectionWorkLinkService collectionWorkLinkService,
                            IResearcherStatisticsService researcherStatisticsService,
                            IMapCoversToLocal coverMapper,
                            IUpgradableSpecification upgradableSpecification,
                            IBroadcastSignalRMessage signalRBroadcaster)
        : base(workService, collectionWorkLinkService, researcherStatisticsService, coverMapper, upgradableSpecification, signalRBroadcaster)
        {
            _workCutoffService = workCutoffService;
        }

        [HttpGet]
        public PagingResource<BookResource> GetCutoffUnmetBooks([FromQuery] PagingRequestResource paging, bool includeAuthor = false, bool monitored = true)
        {
            var pagingResource = new PagingResource<BookResource>(paging);
            var pagingSpec = new PagingSpec<Work>
            {
                Page = pagingResource.Page,
                PageSize = pagingResource.PageSize,
                SortKey = pagingResource.SortKey,
                SortDirection = pagingResource.SortDirection
            };

            if (monitored)
            {
                pagingSpec.FilterClauses.Add(WorkAuthorRepository.WantedSql);
            }
            else
            {
                pagingSpec.FilterClauses.Add($"NOT {WorkAuthorRepository.WantedSql}");
            }

            return pagingSpec.ApplyToPage(_workCutoffService.WorksWhereCutoffUnmet, v => MapToResource(v, includeAuthor));
        }
    }
}
