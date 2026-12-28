using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public class ResearcherEditedService : IHandle<ResearcherEditedEvent>
    {
        private readonly IManageCommandQueue _commandQueueManager;

        public ResearcherEditedService(IManageCommandQueue commandQueueManager)
        {
            _commandQueueManager = commandQueueManager;
        }

        public void Handle(ResearcherEditedEvent message)
        {
            // Refresh Author is we change BookType Preferences
            // or to bring in the rest of a researcher's works (#106)
            var listAll = message.Researcher.ListWorks == ListWorksTypes.All && message.OldResearcher.ListWorks != ListWorksTypes.All;

            if (message.Researcher.MetadataProfileId != message.OldResearcher.MetadataProfileId || listAll)
            {
                _commandQueueManager.Push(new RefreshResearcherCommand(message.Researcher.Id, false));
            }
        }
    }
}
