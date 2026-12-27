using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class ResearcherMovedEvent : IEvent
    {
        public Researcher Researcher { get; set; }
        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }

        public ResearcherMovedEvent(Researcher researcher, string sourcePath, string destinationPath)
        {
            Researcher = researcher;
            SourcePath = sourcePath;
            DestinationPath = destinationPath;
        }
    }
}
