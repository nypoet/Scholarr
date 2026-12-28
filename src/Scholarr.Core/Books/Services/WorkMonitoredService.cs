using System;
using System.Collections.Generic;
using System.Linq;
using NLog;

namespace Scholarr.Core.Books
{
    public interface IWorkMonitoredService
    {
        void SetWorkMonitoredStatus(Researcher researcher, MonitoringOptions monitoringOptions);
    }

    public class WorkMonitoredService : IWorkMonitoredService
    {
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public WorkMonitoredService(IResearcherService researcherService, IWorkService workService, Logger logger)
        {
            _researcherService = researcherService;
            _workService = workService;
            _logger = logger;
        }

        public void SetWorkMonitoredStatus(Researcher researcher, MonitoringOptions monitoringOptions)
        {
            if (monitoringOptions != null)
            {
                _logger.Debug("[{0}] Setting book monitored status.", researcher.Name);

                var works = _workService.GetLinkedWorks(researcher.Id);

                // The choice can switch a work shared with another home researcher on, but never off (#92)
                var shared = works.Where(b => b.ResearcherMetadataId != researcher.ResearcherMetadataId).ToList();
                var sharedOn = shared.Where(b => b.Monitored).ToList();
                var sharedOff = shared.Except(sharedOn).ToList();

                var worksWithFiles = _workService.GetLinkedWorksWithFiles(researcher.Id);

                var worksWithoutFiles = works.Where(c => !worksWithFiles.Select(e => e.Id).Contains(c.Id) && c.ReleaseDate <= DateTime.UtcNow).ToList();

                var monitoredWorks = monitoringOptions.WorksToMonitor;

                // If specific works are passed use those instead of the monitoring options.
                if (monitoredWorks.Any())
                {
                    ToggleWorksMonitoredState(
                        works.Where(s => monitoredWorks.Contains(s.ForeignWorkId)), true);
                    ToggleWorksMonitoredState(
                        works.Where(s => !monitoredWorks.Contains(s.ForeignWorkId)), false);
                }
                else
                {
                    switch (monitoringOptions.Monitor)
                    {
                        case MonitorTypes.All:
                            ToggleWorksMonitoredState(works, true);
                            break;
                        case MonitorTypes.Future:
                            _logger.Debug("Unmonitoring Books with Files");
                            ToggleWorksMonitoredState(works.Where(e => worksWithFiles.Select(c => c.Id).Contains(e.Id)), false);
                            _logger.Debug("Unmonitoring Books without Files");
                            ToggleWorksMonitoredState(works.Where(e => worksWithoutFiles.Select(c => c.Id).Contains(e.Id)), false);

                            // This choice leaves unpublished works as they are, which is right for the
                            // researcher's own (new ones start on) but not for shared ones
                            ToggleWorksMonitoredState(sharedOff.Where(e => e.ReleaseDate > DateTime.UtcNow && worksWithFiles.All(c => c.Id != e.Id)), true);
                            break;
                        case MonitorTypes.None:
                            ToggleWorksMonitoredState(works, false);
                            break;
                        case MonitorTypes.Missing:
                            _logger.Debug("Unmonitoring Books with Files");
                            ToggleWorksMonitoredState(works.Where(e => worksWithFiles.Select(c => c.Id).Contains(e.Id)), false);
                            _logger.Debug("Monitoring Books without Files");
                            ToggleWorksMonitoredState(works.Where(e => worksWithoutFiles.Select(c => c.Id).Contains(e.Id)), true);
                            break;
                        case MonitorTypes.Existing:
                            _logger.Debug("Monitoring Books with Files");
                            ToggleWorksMonitoredState(works.Where(e => worksWithFiles.Select(c => c.Id).Contains(e.Id)), true);
                            _logger.Debug("Unmonitoring Books without Files");
                            ToggleWorksMonitoredState(works.Where(e => worksWithoutFiles.Select(c => c.Id).Contains(e.Id)), false);
                            break;
                        case MonitorTypes.Latest:
                            ToggleWorksMonitoredState(works, false);
                            ToggleWorksMonitoredState(works.OrderByDescending(e => e.ReleaseDate).Take(1), true);
                            break;
                        case MonitorTypes.First:
                            ToggleWorksMonitoredState(works, false);
                            ToggleWorksMonitoredState(works.OrderBy(e => e.ReleaseDate).Take(1), true);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }

                ToggleWorksMonitoredState(sharedOn, true);

                // Use individual update to ensure updates are sent to frontend
                foreach (var work in works.Except(shared).Concat(sharedOff.Where(b => b.Monitored)))
                {
                    _workService.UpdateWork(work);
                }
            }

            _researcherService.UpdateResearcher(researcher);
        }

        private void ToggleWorksMonitoredState(IEnumerable<Work> works, bool monitored)
        {
            foreach (var work in works)
            {
                work.Monitored = monitored;
            }
        }
    }
}
