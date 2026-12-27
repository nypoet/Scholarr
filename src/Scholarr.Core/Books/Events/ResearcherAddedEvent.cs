using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class ResearcherAddedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public bool DoRefresh { get; private set; }

        public ResearcherAddedEvent(Researcher researcher, bool doRefresh = true)
        {
            Researcher = researcher;
            DoRefresh = doRefresh;
        }
    }
}
