using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public class WorkAddedHandler : IHandle<WorkAddedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public WorkAddedHandler(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(WorkAddedEvent message)
        {
            if (message.DoRefresh)
            {
                _commandQueueManager.Push(new RefreshResearcherCommand(message.Work.Researcher.Value.Id));
            }
        }
    }
}
