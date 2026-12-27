using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.Events
{
    public class ResearcherScanSkippedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public ResearcherScanSkippedReason Reason { get; private set; }

        public ResearcherScanSkippedEvent(Researcher researcher, ResearcherScanSkippedReason reason)
        {
            Researcher = researcher;
            Reason = reason;
        }
    }

    public enum ResearcherScanSkippedReason
    {
        RootFolderDoesNotExist,
        RootFolderIsEmpty
    }
}
