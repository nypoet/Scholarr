using NLog;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine.Specifications.Search
{
    public class ResearcherSpecification : IDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public ResearcherSpecification(Logger logger)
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

            _logger.Debug("Checking if researcher matches searched researcher");

            if (remoteWork.Researcher.Id != searchCriteria.Researcher.Id)
            {
                _logger.Debug("Researcher {0} does not match {1}", remoteWork.Researcher, searchCriteria.Researcher);
                return Decision.Reject("Wrong researcher");
            }

            return Decision.Accept();
        }
    }
}
