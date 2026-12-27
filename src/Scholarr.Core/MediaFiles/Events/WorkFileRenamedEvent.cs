using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class WorkFileRenamedEvent : IEvent
    {
        public Author Author { get; private set; }
        public WorkFile WorkFile { get; private set; }
        public string OriginalPath { get; private set; }

        public WorkFileRenamedEvent(Author author, WorkFile workFile, string originalPath)
        {
            Author = author;
            WorkFile = workFile;
            OriginalPath = originalPath;
        }
    }
}
