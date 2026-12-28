using System.Linq;
using NLog;
using Scholarr.Core.Books;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine.Specifications.RssSync
{
    public class MonitoredWorkSpecification : IDecisionEngineSpecification
    {
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MonitoredWorkSpecification(IWorkService workService, Logger logger)
        {
            _workService = workService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual Decision IsSatisfiedBy(RemoteWork subject, SearchCriteriaBase searchCriteria)
        {
            if (searchCriteria != null)
            {
                if (!searchCriteria.MonitoredWorksOnly)
                {
                    _logger.Debug("Skipping monitored check during search");
                    return Decision.Accept();
                }
            }

            if (!subject.Researcher.Monitored && !CoAuthorsMonitored(subject))
            {
                _logger.Debug("{0} is present in the DB but not tracked. Rejecting.", subject.Researcher);
                return Decision.Reject("Researcher is not monitored");
            }

            var monitoredCount = subject.Works.Count(work => work.Monitored);
            if (monitoredCount == subject.Works.Count)
            {
                return Decision.Accept();
            }

            if (subject.Works.Count == 1)
            {
                _logger.Debug("Work is not monitored. Rejecting", monitoredCount, subject.Works.Count);
                return Decision.Reject("Work is not monitored");
            }

            if (monitoredCount == 0)
            {
                _logger.Debug("No works in the release are monitored. Rejecting", monitoredCount, subject.Works.Count);
            }
            else
            {
                _logger.Debug("Only {0}/{1} works in the release are monitored. Rejecting", monitoredCount, subject.Works.Count);
            }

            return Decision.Reject("Work is not monitored");
        }

        // A shared work also counts when another of its library researchers is monitored (#92)
        private bool CoAuthorsMonitored(RemoteWork subject)
        {
            var ids = subject.Works.Select(b => b.Id).Distinct().ToList();

            return ids.Any() && _workService.WithMonitoredResearcher(ids).Count == ids.Count;
        }
    }
}
