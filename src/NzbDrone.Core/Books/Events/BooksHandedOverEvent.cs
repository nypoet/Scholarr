using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Books.Events
{
    // Shared works have a new home researcher. Whatever is stored per researcher follows its work.
    public class BooksHandedOverEvent : IEvent
    {
        public List<Book> Books { get; private set; }
        public Author From { get; private set; }
        public Author To { get; private set; }

        public BooksHandedOverEvent(List<Book> books, Author from, Author to)
        {
            Books = books;
            From = from;
            To = to;
        }
    }
}
