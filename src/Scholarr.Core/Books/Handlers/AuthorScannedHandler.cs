using NLog;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public class AuthorScannedHandler : IHandle<AuthorScannedEvent>,
                                        IHandle<AuthorScanSkippedEvent>
    {
        private readonly IWorkMonitoredService _workMonitoredService;
        private readonly IAuthorService _authorService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IWorkAddedService _workAddedService;
        private readonly Logger _logger;

        public AuthorScannedHandler(IWorkMonitoredService workMonitoredService,
                                    IAuthorService authorService,
                                    IManageCommandQueue commandQueueManager,
                                    IWorkAddedService workAddedService,
                                    Logger logger)
        {
            _workMonitoredService = workMonitoredService;
            _authorService = authorService;
            _commandQueueManager = commandQueueManager;
            _workAddedService = workAddedService;
            _logger = logger;
        }

        private void HandleScanEvents(Author author)
        {
            if (author.AddOptions != null)
            {
                _logger.Info("[{0}] was recently added, performing post-add actions", author.Name);
                _workMonitoredService.SetWorkMonitoredStatus(author, author.AddOptions);

                if (author.AddOptions.SearchForMissingBooks)
                {
                    _commandQueueManager.Push(new MissingBookSearchCommand(author.Id));
                }

                author.AddOptions = null;
                _authorService.RemoveAddOptions(author);
            }

            _workAddedService.SearchForRecentlyAdded(author.Id);
        }

        public void Handle(AuthorScannedEvent message)
        {
            HandleScanEvents(message.Author);
        }

        public void Handle(AuthorScanSkippedEvent message)
        {
            HandleScanEvents(message.Author);
        }
    }
}
