using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class TrackFolderCreatedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public WorkFile WorkFile { get; private set; }
        public string ResearcherFolder { get; set; }
        public string WorkFolder { get; set; }
        public string TrackFolder { get; set; }

        public TrackFolderCreatedEvent(Researcher researcher, WorkFile workFile)
        {
            Researcher = researcher;
            WorkFile = workFile;
        }
    }
}
