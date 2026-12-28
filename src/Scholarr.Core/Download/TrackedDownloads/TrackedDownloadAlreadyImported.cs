using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.History;

namespace Scholarr.Core.Download.TrackedDownloads
{
    public interface ITrackedDownloadAlreadyImported
    {
        bool IsImported(TrackedDownload trackedDownload, List<EntityHistory> historyItems);
    }

    public class TrackedDownloadAlreadyImported : ITrackedDownloadAlreadyImported
    {
        private readonly Logger _logger;

        public TrackedDownloadAlreadyImported(Logger logger)
        {
            _logger = logger;
        }

        public bool IsImported(TrackedDownload trackedDownload, List<EntityHistory> historyItems)
        {
            _logger.Trace("Checking if all works for '{0}' have been imported", trackedDownload.DownloadItem.Title);

            if (historyItems.Empty())
            {
                _logger.Trace("No history for {0}", trackedDownload.DownloadItem.Title);
                return false;
            }

            if (trackedDownload.RemoteWork == null || trackedDownload.RemoteWork.Works == null)
            {
                return true;
            }

            var allWorksImportedInHistory = trackedDownload.RemoteWork.Works.All(work =>
            {
                var lastHistoryItem = historyItems.FirstOrDefault(h => h.WorkId == work.Id);

                if (lastHistoryItem == null)
                {
                    _logger.Trace($"No history for work: {work}");
                    return false;
                }

                _logger.Trace($"Last event for work: {work} is: {lastHistoryItem.EventType}");

                return lastHistoryItem.EventType == EntityHistoryEventType.WorkFileImported;
            });

            _logger.Trace("All works for '{0}' have been imported: {1}", trackedDownload.DownloadItem.Title, allWorksImportedInHistory);

            return allWorksImportedInHistory;
        }
    }
}
