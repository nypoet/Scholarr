using Scholarr.Common.Messaging;
using Scholarr.Core.Download.TrackedDownloads;

namespace Scholarr.Core.Download
{
    public class DownloadCompletedEvent : IEvent
    {
        public TrackedDownload TrackedDownload { get; private set; }
        public int ResearcherId { get; set; }

        public DownloadCompletedEvent(TrackedDownload trackedDownload, int researcherId)
        {
            TrackedDownload = trackedDownload;
            ResearcherId = researcherId;
        }
    }
}
