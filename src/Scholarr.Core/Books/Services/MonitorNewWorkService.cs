using System;
using System.Collections.Generic;
using System.Linq;
using NLog;

namespace Scholarr.Core.Books
{
    public interface IMonitorNewWorkService
    {
        bool ShouldMonitorNewWork(Work addedWork, List<Work> existingWorks, NewItemMonitorTypes author);
        void MonitorForCoAuthors(List<Work> addedWorks, Author home);
    }

    public class MonitorNewWorkService : IMonitorNewWorkService
    {
        private readonly IAuthorService _authorService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MonitorNewWorkService(IAuthorService authorService, IWorkService workService, Logger logger)
        {
            _authorService = authorService;
            _workService = workService;
            _logger = logger;
        }

        public bool ShouldMonitorNewWork(Work addedWork, List<Work> existingWorks, NewItemMonitorTypes monitorNewItems)
        {
            if (monitorNewItems == NewItemMonitorTypes.None)
            {
                return false;
            }

            if (monitorNewItems == NewItemMonitorTypes.All)
            {
                return true;
            }

            if (monitorNewItems == NewItemMonitorTypes.New)
            {
                var newest = existingWorks.MaxBy(x => x.ReleaseDate ?? DateTime.MinValue)?.ReleaseDate ?? DateTime.MinValue;

                return (addedWork.ReleaseDate ?? DateTime.MinValue) >= newest;
            }

            throw new NotImplementedException($"Unknown new item monitor type {monitorNewItems}");
        }

        // Switches on new works that the home researcher's choice left off, but that a monitored
        // co-author's choice for new works asks for (#92)
        public void MonitorForCoAuthors(List<Work> addedWorks, Author home)
        {
            var off = addedWorks.Where(b => !b.Monitored && b.WorkAuthors?.Value != null).ToList();

            if (!off.Any())
            {
                return;
            }

            foreach (var coAuthor in _authorService.GetAllAuthors().Where(a => a.Id != home.Id && a.Monitored && a.MonitorNewItems != NewItemMonitorTypes.None))
            {
                var shared = off.Where(b => b.WorkAuthors.Value.Any(w => w.ForeignAuthorId == coAuthor.ForeignAuthorId)).ToList();

                if (!shared.Any())
                {
                    continue;
                }

                var existing = _workService.GetLinkedWorks(coAuthor.Id);

                foreach (var work in shared.Where(b => ShouldMonitorNewWork(b, existing, coAuthor.MonitorNewItems)))
                {
                    work.Monitored = true;
                }
            }
        }
    }
}
