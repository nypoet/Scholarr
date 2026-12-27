using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class WorkAddedEvent : IEvent
    {
        public Work Work { get; private set; }
        public bool DoRefresh { get; private set; }

        public WorkAddedEvent(Work work, bool doRefresh = true)
        {
            Work = work;
            DoRefresh = doRefresh;
        }
    }
}
