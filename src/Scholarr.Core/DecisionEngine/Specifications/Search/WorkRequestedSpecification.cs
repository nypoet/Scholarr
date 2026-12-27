using System.Linq;
using NLog;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine.Specifications.Search
{
    public class WorkRequestedSpecification : IDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public WorkRequestedSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public Decision IsSatisfiedBy(RemoteWork remoteWork, SearchCriteriaBase searchCriteria)
        {
            if (searchCriteria == null)
            {
                return Decision.Accept();
            }

            var criteriaWork = searchCriteria.Works.Select(v => v.Id).ToList();
            var remoteWorks = remoteWork.Works.Select(v => v.Id).ToList();

            if (!criteriaWork.Intersect(remoteWorks).Any())
            {
                _logger.Debug("Release rejected since the book wasn't requested: {0}", remoteWork.ParsedWorkInfo);
                return Decision.Reject("Book wasn't requested");
            }

            return Decision.Accept();
        }
    }
}
