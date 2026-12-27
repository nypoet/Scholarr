using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class WorkVersionDeletedEvent : IEvent
    {
        public WorkVersion WorkVersion { get; private set; }

        public WorkVersionDeletedEvent(WorkVersion workVersion)
        {
            WorkVersion = workVersion;
        }
    }
}
