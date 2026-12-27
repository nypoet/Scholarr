using System.Collections.Generic;
using Scholarr.Common.Messaging;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Download
{
    public class DownloadIgnoredEvent : IEvent
    {
        public int ResearcherId { get; set; }
        public List<int> WorkIds { get; set; }
        public QualityModel Quality { get; set; }
        public string SourceTitle { get; set; }
        public DownloadClientItemClientInfo DownloadClientInfo { get; set; }
        public string DownloadId { get; set; }
        public string Message { get; set; }
        public TrackedDownload TrackedDownload { get; set; }
    }
}
