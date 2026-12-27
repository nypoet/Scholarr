using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Cache;
using Scholarr.Core.Books.Events;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.ResearcherStats
{
    public interface IResearcherStatisticsService
    {
        List<ResearcherStatistics> ResearcherStatistics();
        ResearcherStatistics ResearcherStatistics(int researcherId);
    }

    public class ResearcherStatisticsService : IResearcherStatisticsService,
        IHandle<ResearcherAddedEvent>,
        IHandle<ResearcherUpdatedEvent>,
        IHandle<ResearcherDeletedEvent>,
        IHandle<WorkAddedEvent>,
        IHandle<WorkDeletedEvent>,
        IHandle<WorkImportedEvent>,
        IHandle<WorkEditedEvent>,
        IHandle<WorkUpdatedEvent>,
        IHandle<WorkFileDeletedEvent>
    {
        private readonly IResearcherStatisticsRepository _researcherStatisticsRepository;
        private readonly ICached<List<WorkStatistics>> _cache;

        public ResearcherStatisticsService(IResearcherStatisticsRepository researcherStatisticsRepository,
                                       ICacheManager cacheManager)
        {
            _researcherStatisticsRepository = researcherStatisticsRepository;
            _cache = cacheManager.GetCache<List<WorkStatistics>>(GetType());
        }

        public List<ResearcherStatistics> ResearcherStatistics()
        {
            var workStatistics = _cache.Get("AllAuthors", () => _researcherStatisticsRepository.ResearcherStatistics());

            return workStatistics.GroupBy(s => s.ResearcherId).Select(s => MapResearcherStatistics(s.ToList())).ToList();
        }

        public ResearcherStatistics ResearcherStatistics(int researcherId)
        {
            var stats = _cache.Get(researcherId.ToString(), () => _researcherStatisticsRepository.ResearcherStatistics(researcherId));

            if (stats == null || stats.Count == 0)
            {
                return new ResearcherStatistics();
            }

            return MapResearcherStatistics(stats);
        }

        private ResearcherStatistics MapResearcherStatistics(List<WorkStatistics> workStatistics)
        {
            var researcherStatistics = new ResearcherStatistics
            {
                ResearcherId = workStatistics.First().ResearcherId,
                WorkFileCount = workStatistics.Sum(s => s.WorkFileCount),
                WorkCount = workStatistics.Sum(s => s.WorkCount),
                AvailableWorkCount = workStatistics.Sum(s => s.AvailableWorkCount),
                TotalWorkCount = workStatistics.Sum(s => s.TotalWorkCount),
                SizeOnDisk = workStatistics.Sum(s => s.SizeOnDisk),
                WorkStatistics = workStatistics
            };

            return researcherStatistics;
        }

        // A shared work counts for several researchers, so any change clears all of them (#90)
        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(ResearcherAddedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(ResearcherUpdatedEvent message)
        {
            _cache.Clear();
        }

        [EventHandleOrder(EventHandleOrder.First)]
        public void Handle(ResearcherDeletedEvent message)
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
