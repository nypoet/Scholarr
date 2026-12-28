using NLog;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public class ResearcherScannedHandler : IHandle<ResearcherScannedEvent>,
                                        IHandle<ResearcherScanSkippedEvent>
    {
        private readonly IWorkMonitoredService _workMonitoredService;
        private readonly IResearcherService _researcherService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IWorkAddedService _workAddedService;
        private readonly Logger _logger;

        public ResearcherScannedHandler(IWorkMonitoredService workMonitoredService,
                                    IResearcherService researcherService,
                                    IManageCommandQueue commandQueueManager,
                                    IWorkAddedService workAddedService,
                                    Logger logger)
        {
            _workMonitoredService = workMonitoredService;
            _researcherService = researcherService;
            _commandQueueManager = commandQueueManager;
            _workAddedService = workAddedService;
            _logger = logger;
        }

        private void HandleScanEvents(Researcher researcher)
        {
            if (researcher.AddOptions != null)
            {
                _logger.Info("[{0}] was recently added, performing post-add actions", researcher.Name);
                _workMonitoredService.SetWorkMonitoredStatus(researcher, researcher.AddOptions);

                if (researcher.AddOptions.SearchForMissingWorks)
                {
                    _commandQueueManager.Push(new MissingWorkSearchCommand(researcher.Id));
                }

                researcher.AddOptions = null;
                _researcherService.RemoveAddOptions(researcher);
            }

            _workAddedService.SearchForRecentlyAdded(researcher.Id);
        }

        public void Handle(ResearcherScannedEvent message)
        {
            HandleScanEvents(message.Researcher);
        }

        public void Handle(ResearcherScanSkippedEvent message)
        {
            HandleScanEvents(message.Researcher);
        }
    }
}
