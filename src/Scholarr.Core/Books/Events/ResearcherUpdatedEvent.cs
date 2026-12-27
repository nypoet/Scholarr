using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class ResearcherUpdatedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }

        public ResearcherUpdatedEvent(Researcher researcher)
        {
            Researcher = researcher;
        }
    }
}
