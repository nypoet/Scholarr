using Scholarr.Common.Messaging;
using Scholarr.Core.Download.TrackedDownloads;

namespace Scholarr.Core.MediaFiles.Events
{
    public class BookImportIncompleteEvent : IEvent
    {
        public TrackedDownload TrackedDownload { get; private set; }

        public BookImportIncompleteEvent(TrackedDownload trackedDownload)
        {
            TrackedDownload = trackedDownload;
        }
    }
}
