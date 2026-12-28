using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Download
{
    public interface IIgnoredDownloadService
    {
        bool IgnoreDownload(TrackedDownload trackedDownload);
    }

    public class IgnoredDownloadService : IIgnoredDownloadService
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public IgnoredDownloadService(IEventAggregator eventAggregator,
                                      Logger logger)
        {
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public bool IgnoreDownload(TrackedDownload trackedDownload)
        {
            var researcher = trackedDownload.RemoteWork.Researcher;
            var works = trackedDownload.RemoteWork.Works;

            if (researcher == null || works.Empty())
            {
                _logger.Warn("Unable to ignore download for unknown researcher/work");
                return false;
            }

            var downloadIgnoredEvent = new DownloadIgnoredEvent
            {
                ResearcherId = researcher.Id,
                WorkIds = works.Select(e => e.Id).ToList(),
                Quality = trackedDownload.RemoteWork.ParsedWorkInfo.Quality,
                SourceTitle = trackedDownload.DownloadItem.Title,
                DownloadClientInfo = trackedDownload.DownloadItem.DownloadClientInfo,
                DownloadId = trackedDownload.DownloadItem.DownloadId,
                TrackedDownload = trackedDownload,
                Message = "Manually ignored"
            };

            _eventAggregator.PublishEvent(downloadIgnoredEvent);
            return true;
        }
    }
}
