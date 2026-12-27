using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class WorkFileRenamedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public WorkFile WorkFile { get; private set; }
        public string OriginalPath { get; private set; }

        public WorkFileRenamedEvent(Researcher researcher, WorkFile workFile, string originalPath)
        {
            Researcher = researcher;
            WorkFile = workFile;
            OriginalPath = originalPath;
        }
    }
}
