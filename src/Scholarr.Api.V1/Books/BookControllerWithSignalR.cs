using System.Collections.Generic;
using System.Linq;
using Scholarr.Api.V1.Author;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.MediaCover;
using Scholarr.Core.ResearcherStats;
using Scholarr.Http.REST;
using Scholarr.SignalR;

namespace Scholarr.Api.V1.Books
{
    public abstract class BookControllerWithSignalR : RestControllerWithSignalR<BookResource, Work>
    {
        protected readonly IWorkService _workService;
        protected readonly ICollectionWorkLinkService _collectionWorkLinkService;
        protected readonly IResearcherStatisticsService _researcherStatisticsService;
        protected readonly IUpgradableSpecification _qualityUpgradableSpecification;
        protected readonly IMapCoversToLocal _coverMapper;

        protected BookControllerWithSignalR(IWorkService workService,
                                        ICollectionWorkLinkService collectionWorkLinkService,
                                        IResearcherStatisticsService researcherStatisticsService,
                                        IMapCoversToLocal coverMapper,
                                        IUpgradableSpecification qualityUpgradableSpecification,
                                        IBroadcastSignalRMessage signalRBroadcaster)
            : base(signalRBroadcaster)
        {
            _workService = workService;
            _collectionWorkLinkService = collectionWorkLinkService;
            _researcherStatisticsService = researcherStatisticsService;
            _coverMapper = coverMapper;
            _qualityUpgradableSpecification = qualityUpgradableSpecification;
        }

        protected override BookResource GetResourceById(int id)
        {
            var work = _workService.GetWork(id);
            var resource = MapToResource(work, true);
            return resource;
        }

        protected override BookResource GetResourceByIdForBroadcast(int id)
        {
            var work = _workService.GetWork(id);
            var resource = MapToResource(work, false);
            return resource;
        }

        protected virtual BookResource MapToResource(Work book, bool includeAuthor)
        {
            var resource = book.ToResource();

            if (includeAuthor)
            {
                var researcher = book.Researcher.Value;

                resource.Author = researcher.ToResource();
            }

            FetchAndLinkWorkStatistics(resource);
            MapCoversToLocal(resource);

            return resource;
        }

        protected virtual List<BookResource> MapToResource(List<Work> books, bool includeAuthor)
        {
            var collectionLinks = _collectionWorkLinkService.GetLinksByWork(books.Select(x => x.Id).ToList())
                .GroupBy(x => x.WorkId)
                .ToDictionary(x => x.Key, y => y.ToList());

            foreach (var work in books)
            {
                if (collectionLinks.TryGetValue(work.Id, out var links))
                {
                    work.CollectionLinks = links;
                }
                else
                {
                    work.CollectionLinks = new List<CollectionWorkLink>();
                }
            }

            _workService.LoadWorkAuthors(books);

            var result = books.ToResource();

            if (includeAuthor)
            {
                var researcherDict = new Dictionary<int, Scholarr.Core.Books.Researcher>();
                for (var i = 0; i < books.Count; i++)
                {
                    var work = books[i];
                    var resource = result[i];
                    var researcher = researcherDict.GetValueOrDefault(books[i].ResearcherMetadataId) ?? work.Researcher?.Value;
                    researcherDict[researcher.ResearcherMetadataId] = researcher;

                    resource.Author = researcher.ToResource();
                }
            }

            var researcherStats = _researcherStatisticsService.ResearcherStatistics();
            LinkResearcherStatistics(result, researcherStats);
            MapCoversToLocal(result.ToArray());

            return result;
        }

        private void FetchAndLinkWorkStatistics(BookResource resource)
        {
            LinkResearcherStatistics(resource, _researcherStatisticsService.ResearcherStatistics(resource.AuthorId));
        }

        private void LinkResearcherStatistics(List<BookResource> resources, List<ResearcherStatistics> researcherStatistics)
        {
            var workStatsDict = researcherStatistics.SelectMany(x => x.WorkStatistics).DistinctBy(x => x.WorkId).ToDictionary(x => x.WorkId);

            foreach (var work in resources)
            {
                if (workStatsDict.TryGetValue(work.Id, out var stats))
                {
                    work.Statistics = stats.ToResource();
                }
            }
        }

        private void LinkResearcherStatistics(BookResource resource, ResearcherStatistics researcherStatistics)
        {
            if (researcherStatistics?.WorkStatistics != null)
            {
                var dictWorkStats = researcherStatistics.WorkStatistics.ToDictionary(v => v.WorkId);

                resource.Statistics = dictWorkStats.GetValueOrDefault(resource.Id).ToResource();
            }
        }

        private void MapCoversToLocal(params BookResource[] works)
        {
            foreach (var workResource in works)
            {
                _coverMapper.ConvertToLocalUrls(workResource.Id, MediaCoverEntity.Book, workResource.Images);
                workResource.FigureUrl = _coverMapper.GetFigureUrl(workResource.Id);
            }
        }
    }
}
