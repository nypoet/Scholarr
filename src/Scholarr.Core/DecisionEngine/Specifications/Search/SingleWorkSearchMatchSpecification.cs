using System.Linq;
using NLog;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine.Specifications.Search
{
    public class SingleWorkSearchMatchSpecification : IDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SingleWorkSearchMatchSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual Decision IsSatisfiedBy(RemoteWork remoteWork, SearchCriteriaBase searchCriteria)
        {
            if (searchCriteria == null)
            {
                return Decision.Accept();
            }

            var singleWorkSpec = searchCriteria as WorkSearchCriteria;
            if (singleWorkSpec == null)
            {
                return Decision.Accept();
            }

            if (!remoteWork.ParsedWorkInfo.WorkTitle.Any())
            {
                _logger.Debug("Full discography result during single book search, skipping.");
                return Decision.Reject("Full researcher pack");
            }

            return Decision.Accept();
        }
    }
}
