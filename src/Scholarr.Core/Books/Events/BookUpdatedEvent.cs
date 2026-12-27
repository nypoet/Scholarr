using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class BookUpdatedEvent : IEvent
    {
        public Book Book { get; private set; }

        public BookUpdatedEvent(Book book)
        {
            Book = book;
        }
    }
}
