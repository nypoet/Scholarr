using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Cache;
using Scholarr.Core.Books.Events;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.AuthorStats
{
    public interface IAuthorStatisticsService
    {
        List<AuthorStatistics> AuthorStatistics();
        AuthorStatistics AuthorStatistics(int authorId);
    }

    public class AuthorStatisticsService : IAuthorStatisticsService,
        IHandle<AuthorAddedEvent>,
        IHandle<AuthorUpdatedEvent>,
        IHandle<AuthorDeletedEvent>,
        IHandle<WorkAddedEvent>,
        IHandle<WorkDeletedEvent>,
        IHandle<WorkImportedEvent>,
        IHandle<WorkEditedEvent>,
        IHandle<WorkUpdatedEvent>,
        IHandle<WorkFileDeletedEvent>
    {
        private readonly IAuthorStatisticsRepository _authorStatisticsRepository;
        private readonly ICached<List<WorkStatistics>> _cache;

        public AuthorStatisticsService(IAuthorStatisticsRepository authorStatisticsRepository,
                                       ICacheManager cacheManager)
        {
            _authorStatisticsRepository = authorStatisticsRepository;
            _cache = cacheManager.GetCache<List<WorkStatistics>>(GetType());
        }

        public List<AuthorStatistics> AuthorStatistics()
        {
            var workStatistics = _cache.Get("AllAuthors", () => _authorStatisticsRepository.AuthorStatistics());

            return workStatistics.GroupBy(s => s.AuthorId).Select(s => MapAuthorStatistics(s.ToList())).ToList();
        }

        public AuthorStatistics AuthorStatistics(int authorId)
        {
            var stats = _cache.Get(authorId.ToString(), () => _authorStatisticsRepository.AuthorStatistics(authorId));

            if (stats == null || stats.Count == 0)
            {
                return new AuthorStatistics();
            }

            return MapAuthorStatistics(stats);
        }

        private AuthorStatistics MapAuthorStatistics(List<WorkStatistics> workStatistics)
        {
            var authorStatistics = new AuthorStatistics
            {
                AuthorId = workStatistics.First().AuthorId,
                BookFileCount = workStatistics.Sum(s => s.BookFileCount),
                BookCount = workStatistics.Sum(s => s.BookCount),
                AvailableBookCount = workStatistics.Sum(s => s.AvailableBookCount),
                TotalBookCount = workStatistics.Sum(s => s.TotalBookCount),
                SizeOnDisk = workStatistics.Sum(s => s.SizeOnDisk),
                WorkStatistics = workStatistics
            };

            return authorStatistics;
        }

        // A shared work counts for several researchers, so any change clears all of them (#90)
        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(AuthorAddedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(AuthorUpdatedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(AuthorDeletedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(WorkAddedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(WorkDeletedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(WorkImportedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(WorkEditedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(WorkUpdatedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(WorkFileDeletedEvent message)
        {
            _cache.Clear();
        }
    }
}
