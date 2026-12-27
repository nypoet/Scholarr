using Scholarr.Core.Qualities;

namespace Scholarr.Core.Notifications
{
    public class DownloadFailedMessage
    {
        public string Message { get; set; }
        public string SourceTitle { get; set; }
        public QualityModel Quality { get; set; }
        public string DownloadClient { get; set; }
        public string DownloadId { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
