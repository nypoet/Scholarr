using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Books.Events
{
    // Sent just before a researcher is deleted, while their works and files can still be read
    public class AuthorDeletingEvent : IEvent
    {
        public Author Author { get; private set; }
        public bool DeleteFiles { get; private set; }

        public AuthorDeletingEvent(Author author, bool deleteFiles)
        {
            Author = author;
            DeleteFiles = deleteFiles;
        }
    }
}
