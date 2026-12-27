using System.Collections.Generic;
using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class AuthorRenamedEvent : IEvent
    {
        public Author Author { get; private set; }
        public List<RenamedBookFile> RenamedFiles { get; private set; }

        public AuthorRenamedEvent(Author author, List<RenamedBookFile> renamedFiles)
        {
            Author = author;
            RenamedFiles = renamedFiles;
        }
    }
}
