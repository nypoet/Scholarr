using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaCover
{
    public class MediaCoversUpdatedEvent : IEvent
    {
        public Author Author { get; set; }
        public Book Book { get; set; }

        public MediaCoversUpdatedEvent(Author author)
        {
            Author = author;
        }

        public MediaCoversUpdatedEvent(Book book)
        {
            Book = book;
        }
    }
}
