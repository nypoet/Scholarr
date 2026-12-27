using Scholarr.Common.Messaging;
using Scholarr.Core.Download.TrackedDownloads;

namespace Scholarr.Core.MediaFiles.Events
{
    public class WorkImportIncompleteEvent : IEvent
    {
        public TrackedDownload TrackedDownload { get; private set; }

        public WorkImportIncompleteEvent(TrackedDownload trackedDownload)
        {
            TrackedDownload = trackedDownload;
        }
    }
}
