using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class WorkEditedEvent : IEvent
    {
        public Work Work { get; private set; }
        public Work OldWork { get; private set; }

        public WorkEditedEvent(Work work, Work oldWork)
        {
            Work = work;
            OldWork = oldWork;
        }
    }
}
