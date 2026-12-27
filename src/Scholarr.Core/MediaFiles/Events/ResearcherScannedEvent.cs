using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class ResearcherScannedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }

        public ResearcherScannedEvent(Researcher researcher)
        {
            Researcher = researcher;
        }
    }
}
