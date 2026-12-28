using NLog;
using Scholarr.Core.Indexers;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Delay;

namespace Scholarr.Core.DecisionEngine.Specifications
{
    public class ProtocolSpecification : IDecisionEngineSpecification
    {
        private readonly IDelayProfileService _delayProfileService;
        private readonly Logger _logger;

        public ProtocolSpecification(IDelayProfileService delayProfileService,
                                     Logger logger)
        {
            _delayProfileService = delayProfileService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual Decision IsSatisfiedBy(RemoteWork subject, SearchCriteriaBase searchCriteria)
        {
            var delayProfile = _delayProfileService.BestForTags(subject.Researcher.Tags);

            if (subject.Release.DownloadProtocol == DownloadProtocol.Usenet && !delayProfile.EnableUsenet)
            {
                _logger.Debug("[{0}] Usenet is not enabled for this researcher", subject.Release.Title);
                return Decision.Reject("Usenet is not enabled for this researcher");
            }

            if (subject.Release.DownloadProtocol == DownloadProtocol.Torrent && !delayProfile.EnableTorrent)
            {
                _logger.Debug("[{0}] Torrent is not enabled for this researcher", subject.Release.Title);
                return Decision.Reject("Torrent is not enabled for this researcher");
            }

            if (subject.Release.DownloadProtocol == DownloadProtocol.Direct && !delayProfile.EnableDirect)
            {
                _logger.Debug("[{0}] Direct downloads are not enabled for this researcher", subject.Release.Title);
                return Decision.Reject("Direct downloads are not enabled for this researcher");
            }

            return Decision.Accept();
        }
    }
}
