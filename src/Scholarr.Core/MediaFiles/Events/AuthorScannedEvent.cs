using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class AuthorScannedEvent : IEvent
    {
        public Author Author { get; private set; }

        public AuthorScannedEvent(Author author)
        {
            Author = author;
        }
    }
}
