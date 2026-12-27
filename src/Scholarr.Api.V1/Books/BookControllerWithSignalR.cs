using System.Collections.Generic;
using System.Linq;
using Scholarr.Api.V1.Author;
using Scholarr.Core.AuthorStats;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.MediaCover;
using Scholarr.Http.REST;
using Scholarr.SignalR;

namespace Scholarr.Api.V1.Books
{
    public abstract class BookControllerWithSignalR : RestControllerWithSignalR<BookResource, Work>
    {
        protected readonly IWorkService _bookService;
        protected readonly ISeriesWorkLinkService _seriesBookLinkService;
        protected readonly IAuthorStatisticsService _authorStatisticsService;
        protected readonly IUpgradableSpecification _qualityUpgradableSpecification;
        protected readonly IMapCoversToLocal _coverMapper;

        protected BookControllerWithSignalR(IWorkService workService,
                                        ISeriesWorkLinkService seriesWorkLinkService,
                                        IAuthorStatisticsService authorStatisticsService,
                                        IMapCoversToLocal coverMapper,
                                        IUpgradableSpecification qualityUpgradableSpecification,
                                        IBroadcastSignalRMessage signalRBroadcaster)
            : base(signalRBroadcaster)
        {
            _bookService = workService;
            _seriesBookLinkService = seriesWorkLinkService;
            _authorStatisticsService = authorStatisticsService;
            _coverMapper = coverMapper;
            _qualityUpgradableSpecification = qualityUpgradableSpecification;
        }

        protected override BookResource GetResourceById(int id)
        {
            var work = _bookService.GetWork(id);
            var resource = MapToResource(work, true);
            return resource;
        }

        protected override BookResource GetResourceByIdForBroadcast(int id)
        {
            var work = _bookService.GetWork(id);
            var resource = MapToResource(work, false);
            return resource;
        }

        protected virtual BookResource MapToResource(Work book, bool includeAuthor)
        {
            var resource = book.ToResource();

            if (includeAuthor)
            {
                var author = book.Author.Value;

                resource.Author = author.ToResource();
            }

            FetchAndLinkWorkStatistics(resource);
            MapCoversToLocal(resource);

            return resource;
        }

        protected virtual List<BookResource> MapToResource(List<Work> books, bool includeAuthor)
        {
            var seriesLinks = _seriesBookLinkService.GetLinksByWork(books.Select(x => x.Id).ToList())
                .GroupBy(x => x.BookId)
                .ToDictionary(x => x.Key, y => y.ToList());

            foreach (var work in books)
            {
                if (seriesLinks.TryGetValue(work.Id, out var links))
                {
                    work.SeriesLinks = links;
                }
                else
                {
                    work.SeriesLinks = new List<SeriesWorkLink>();
                }
            }

            _bookService.LoadWorkAuthors(books);

            var result = books.ToResource();

            if (includeAuthor)
            {
                var authorDict = new Dictionary<int, Scholarr.Core.Books.Author>();
                for (var i = 0; i < books.Count; i++)
                {
                    var work = books[i];
                    var resource = result[i];
                    var author = authorDict.GetValueOrDefault(books[i].AuthorMetadataId) ?? work.Author?.Value;
                    authorDict[author.AuthorMetadataId] = author;

                    resource.Author = author.ToResource();
                }
            }

            var authorStats = _authorStatisticsService.AuthorStatistics();
            LinkAuthorStatistics(result, authorStats);
            MapCoversToLocal(result.ToArray());

            return result;
        }

        private void FetchAndLinkWorkStatistics(BookResource resource)
        {
            LinkAuthorStatistics(resource, _authorStatisticsService.AuthorStatistics(resource.AuthorId));
        }

        private void LinkAuthorStatistics(List<BookResource> resources, List<AuthorStatistics> authorStatistics)
        {
            var workStatsDict = authorStatistics.SelectMany(x => x.WorkStatistics).DistinctBy(x => x.BookId).ToDictionary(x => x.BookId);

            foreach (var work in resources)
            {
                if (workStatsDict.TryGetValue(work.Id, out var stats))
                {
                    work.Statistics = stats.ToResource();
                }
            }
        }

        private void LinkAuthorStatistics(BookResource resource, AuthorStatistics authorStatistics)
        {
            if (authorStatistics?.WorkStatistics != null)
            {
                var dictWorkStats = authorStatistics.WorkStatistics.ToDictionary(v => v.BookId);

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
