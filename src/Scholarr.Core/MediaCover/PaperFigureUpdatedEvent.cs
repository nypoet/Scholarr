using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaCover
{
    public class PaperFigureUpdatedEvent : IEvent
    {
        public Book Book { get; private set; }

        public PaperFigureUpdatedEvent(Book book)
        {
            Book = book;
        }
    }
}
