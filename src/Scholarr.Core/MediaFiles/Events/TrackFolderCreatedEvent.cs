using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class TrackFolderCreatedEvent : IEvent
    {
        public Author Author { get; private set; }
        public WorkFile WorkFile { get; private set; }
        public string AuthorFolder { get; set; }
        public string WorkFolder { get; set; }
        public string TrackFolder { get; set; }

        public TrackFolderCreatedEvent(Author author, WorkFile workFile)
        {
            Author = author;
            WorkFile = workFile;
        }
    }
}
