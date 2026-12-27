using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    // Sent just before a researcher is deleted, while their works and files can still be read
    public class ResearcherDeletingEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public bool DeleteFiles { get; private set; }

        public ResearcherDeletingEvent(Researcher researcher, bool deleteFiles)
        {
            Researcher = researcher;
            DeleteFiles = deleteFiles;
        }
    }
}
