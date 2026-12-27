using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class WorkDeletedEvent : IEvent
    {
        public Work Work { get; private set; }
        public bool DeleteFiles { get; private set; }
        public bool AddImportListExclusion { get; private set; }

        public WorkDeletedEvent(Work work, bool deleteFiles, bool addImportListExclusion)
        {
            Work = work;
            DeleteFiles = deleteFiles;
            AddImportListExclusion = addImportListExclusion;
        }
    }
}
