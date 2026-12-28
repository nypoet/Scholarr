using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class WorkDeletedEvent : IEvent
    {
        public Work Work { get; private set; }
        public bool DeleteFiles { get; private set; }
        public bool AddImportListExclusion { get; private set; }

        // Its researcher was deleted, and this work with them
        public bool WithResearcher { get; private set; }

        public WorkDeletedEvent(Work work, bool deleteFiles, bool addImportListExclusion, bool withResearcher = false)
        {
            Work = work;
            DeleteFiles = deleteFiles;
            AddImportListExclusion = addImportListExclusion;
            WithResearcher = withResearcher;
        }
    }
}
