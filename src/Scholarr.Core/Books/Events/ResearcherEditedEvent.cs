using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class ResearcherEditedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public Researcher OldResearcher { get; private set; }

        public ResearcherEditedEvent(Researcher researcher, Researcher oldResearcher)
        {
            Researcher = researcher;
            OldResearcher = oldResearcher;
        }
    }
}
