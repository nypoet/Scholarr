using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Cache;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Events;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface IWorkAddedService
    {
        void SearchForRecentlyAdded(int researcherId);
    }

    public class WorkAddedService : IHandle<WorkInfoRefreshedEvent>, IWorkAddedService
    {
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IWorkService _workService;
        private readonly Logger _logger;
        private readonly ICached<List<int>> _addedWorksCache;

        public WorkAddedService(ICacheManager cacheManager,
                                   IManageCommandQueue commandQueueManager,
                                   IWorkService workService,
                                   Logger logger)
        {
            _commandQueueManager = commandQueueManager;
            _workService = workService;
            _logger = logger;
            _addedWorksCache = cacheManager.GetCache<List<int>>(GetType());
        }

        public void SearchForRecentlyAdded(int researcherId)
        {
            var allWorks = _workService.GetWorksByResearcher(researcherId);
            var toSearch = allWorks.Where(x => x.AddOptions.SearchForNewWork).ToList();

            if (toSearch.Any())
            {
                toSearch.ForEach(x => x.AddOptions.SearchForNewWork = false);

                _workService.SetAddOptions(toSearch);
            }

            var recentlyAddedIds = _addedWorksCache.Find(researcherId.ToString());
            if (recentlyAddedIds != null)
            {
                toSearch.AddRange(allWorks.Where(x => recentlyAddedIds.Contains(x.Id)));
            }

            if (toSearch.Any())
            {
                _commandQueueManager.Push(new WorkSearchCommand(toSearch.Select(e => e.Id).ToList()));
            }

            _addedWorksCache.Remove(researcherId.ToString());
        }

        public void Handle(WorkInfoRefreshedEvent message)
        {
            if (message.Researcher.AddOptions == null)
            {
                if (message.Added.Empty())
                {
                    _logger.Debug("No new works, skipping search");
                    return;
                }

                if (message.Added.None(a => a.ReleaseDate.HasValue))
                {
                    _logger.Debug("No new works have a release date");
                    return;
                }

                var previouslyReleased = message.Added.Where(a => a.ReleaseDate.HasValue && a.ReleaseDate.Value.Before(DateTime.UtcNow.AddDays(1)) && a.Monitored).ToList();

                if (previouslyReleased.Empty())
                {
                    _logger.Debug("Newly added works all release in the future");
                    return;
                }

                if (!message.Researcher.Monitored)
                {
                    // Works shared with a monitored co-author are still wanted (#92)
                    var wanted = _workService.WithMonitoredResearcher(previouslyReleased.Select(b => b.Id));
                    previouslyReleased = previouslyReleased.Where(b => wanted.Contains(b.Id)).ToList();

                    if (previouslyReleased.Empty())
                    {
                        _logger.Debug("Researcher is not monitored");
                        return;
                    }
                }

                _addedWorksCache.Set(message.Researcher.Id.ToString(), previouslyReleased.Select(e => e.Id).ToList());
            }
        }
    }
}
