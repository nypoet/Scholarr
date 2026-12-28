using NLog;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Download;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.IndexerSearch
{
    public class ResearcherSearchService : IExecute<ResearcherSearchCommand>
    {
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly Logger _logger;

        public ResearcherSearchService(ISearchForReleases releaseSearchService,
            IProcessDownloadDecisions processDownloadDecisions,
            Logger logger)
        {
            _releaseSearchService = releaseSearchService;
            _processDownloadDecisions = processDownloadDecisions;
            _logger = logger;
        }

        public void Execute(ResearcherSearchCommand message)
        {
            var decisions = _releaseSearchService.ResearcherSearch(message.ResearcherId, false, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
            var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

            _logger.ProgressInfo("Researcher search completed. {0} reports downloaded.", processed.Grabbed.Count);
        }
    }
}
