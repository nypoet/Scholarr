using NLog;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.Messaging;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Download
{
    public class RedownloadFailedDownloadService : IHandle<DownloadFailedEvent>
    {
        private readonly IConfigService _configService;
        private readonly IWorkService _workService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;

        public RedownloadFailedDownloadService(IConfigService configService,
                                               IWorkService workService,
                                               IManageCommandQueue commandQueueManager,
                                               Logger logger)
        {
            _configService = configService;
            _workService = workService;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(DownloadFailedEvent message)
        {
            if (message.SkipRedownload)
            {
                _logger.Debug("Skip redownloading requested by user");
                return;
            }

            if (!_configService.AutoRedownloadFailed)
            {
                _logger.Debug("Auto redownloading failed works is disabled");
                return;
            }

            if (message.ReleaseSource == ReleaseSourceType.InteractiveSearch && !_configService.AutoRedownloadFailedFromInteractiveSearch)
            {
                _logger.Debug("Auto redownloading failed works from interactive search is disabled");
                return;
            }

            if (message.WorkIds.Count == 1)
            {
                _logger.Debug("Failed download only contains one work, searching again");

                _commandQueueManager.Push(new WorkSearchCommand(message.WorkIds));

                return;
            }

            var worksInResearcher = _workService.GetWorksByResearcher(message.ResearcherId);

            if (message.WorkIds.Count == worksInResearcher.Count)
            {
                _logger.Debug("Failed download was a full researcher pack, searching again");

                _commandQueueManager.Push(new ResearcherSearchCommand
                {
                    ResearcherId = message.ResearcherId
                });

                return;
            }

            _logger.Debug("Failed download contains multiple works, searching again");

            _commandQueueManager.Push(new WorkSearchCommand(message.WorkIds));
        }
    }
}
