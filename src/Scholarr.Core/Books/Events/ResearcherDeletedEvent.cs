using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class ResearcherDeletedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public bool DeleteFiles { get; private set; }
        public bool AddImportListExclusion { get; private set; }

        public ResearcherDeletedEvent(Researcher researcher, bool deleteFiles, bool addImportListExclusion)
        {
            Researcher = researcher;
            DeleteFiles = deleteFiles;
            AddImportListExclusion = addImportListExclusion;
        }
    }
}
