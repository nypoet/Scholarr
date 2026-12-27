using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaCover
{
    public class MediaCoversUpdatedEvent : IEvent
    {
        public Researcher Researcher { get; set; }
        public Work Work { get; set; }

        public MediaCoversUpdatedEvent(Researcher researcher)
        {
            Researcher = researcher;
        }

        public MediaCoversUpdatedEvent(Work work)
        {
            Work = work;
        }
    }
}
