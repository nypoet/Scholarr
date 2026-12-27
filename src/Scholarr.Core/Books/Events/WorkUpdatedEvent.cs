using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class WorkUpdatedEvent : IEvent
    {
        public Work Work { get; private set; }

        public WorkUpdatedEvent(Work work)
        {
            Work = work;
        }
    }
}
