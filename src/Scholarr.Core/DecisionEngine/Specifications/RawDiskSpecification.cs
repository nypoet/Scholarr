using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine.Specifications
{
    public class RawDiskSpecification : IDecisionEngineSpecification
    {
        private static readonly string[] _cdContainerTypes = new[] { "vob", "iso" };

        private readonly Logger _logger;

        public RawDiskSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual Decision IsSatisfiedBy(RemoteBook subject, SearchCriteriaBase searchCriteria)
        {
            if (subject.Release == null || subject.Release.Container.IsNullOrWhiteSpace())
            {
                return Decision.Accept();
            }

            if (_cdContainerTypes.Contains(subject.Release.Container.ToLower()))
            {
                _logger.Debug("Release contains raw CD, rejecting.");
                return Decision.Reject("Raw CD release");
            }

            return Decision.Accept();
        }
    }
}
