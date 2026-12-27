using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaCover
{
    public class PaperFigureUpdatedEvent : IEvent
    {
        public Work Work { get; private set; }

        public PaperFigureUpdatedEvent(Work work)
        {
            Work = work;
        }
    }
}
