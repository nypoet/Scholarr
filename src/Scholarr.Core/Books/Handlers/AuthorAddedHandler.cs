using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public class AuthorAddedHandler : IHandle<AuthorAddedEvent>,
                                      IHandle<AuthorsImportedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public AuthorAddedHandler(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(AuthorAddedEvent message)
        {
            if (message.DoRefresh)
            {
                _commandQueueManager.Push(new RefreshAuthorCommand(message.Author.Id, true));
            }
        }

        public void Handle(AuthorsImportedEvent message)
        {
            if (message.DoRefresh)
            {
                _commandQueueManager.Push(new BulkRefreshAuthorCommand(message.AuthorIds, true));
            }
        }
    }
}
