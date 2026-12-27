using Scholarr.Core.Books;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Notifications
{
    public class GrabMessage
    {
        public string Message { get; set; }
        public Researcher Researcher { get; set; }
        public RemoteWork RemoteWork { get; set; }
        public QualityModel Quality { get; set; }
        public string DownloadClientType { get; set; }
        public string DownloadClientName { get; set; }
        public string DownloadId { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
