using Scholarr.Common.Messaging;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Download
{
    public class WorkGrabbedEvent : IEvent
    {
        public RemoteWork Work { get; private set; }
        public int DownloadClientId { get; set; }
        public string DownloadClient { get; set; }
        public string DownloadClientName { get; set; }
        public string DownloadId { get; set; }

        public WorkGrabbedEvent(RemoteWork work)
        {
            Work = work;
        }
    }
}
