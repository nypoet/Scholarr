using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class EditionDeletedEvent : IEvent
    {
        public Edition Edition { get; private set; }

        public EditionDeletedEvent(Edition edition)
        {
            Edition = edition;
        }
    }
}
