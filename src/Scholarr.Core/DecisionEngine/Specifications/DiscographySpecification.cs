using System;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine.Specifications
{
    public class DiscographySpecification : IDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public DiscographySpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual Decision IsSatisfiedBy(RemoteWork subject, SearchCriteriaBase searchCriteria)
        {
            if (subject.ParsedWorkInfo.Discography)
            {
                _logger.Debug("Checking if all works in researcher pack have released. {0}", subject.Release.Title);

                if (subject.Works.Any(e => !e.ReleaseDate.HasValue || e.ReleaseDate.Value.After(DateTime.UtcNow)))
                {
                    _logger.Debug("Researcher pack {0} rejected. Not all its works are out yet.", subject.Release.Title);
                    return Decision.Reject("Not all works in the researcher pack are out yet");
                }
            }

            return Decision.Accept();
        }
    }
}
