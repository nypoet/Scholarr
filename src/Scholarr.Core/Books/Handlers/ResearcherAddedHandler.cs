using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public class ResearcherAddedHandler : IHandle<ResearcherAddedEvent>,
                                      IHandle<ResearchersImportedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public ResearcherAddedHandler(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(ResearcherAddedEvent message)
        {
            if (message.DoRefresh)
            {
                _commandQueueManager.Push(new RefreshResearcherCommand(message.Researcher.Id, true));
            }
        }

        public void Handle(ResearchersImportedEvent message)
        {
            if (message.DoRefresh)
            {
                _commandQueueManager.Push(new BulkRefreshResearcherCommand(message.ResearcherIds, true));
            }
        }
    }
}
