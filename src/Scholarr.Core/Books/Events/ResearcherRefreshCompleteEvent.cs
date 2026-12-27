using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class ResearcherRefreshCompleteEvent : IEvent
    {
        public Researcher Researcher { get; set; }

        public ResearcherRefreshCompleteEvent(Researcher researcher)
        {
            Researcher = researcher;
        }
    }
}
