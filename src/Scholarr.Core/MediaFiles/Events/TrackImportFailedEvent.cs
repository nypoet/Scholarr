using System;
using Scholarr.Common.Messaging;
using Scholarr.Core.Download;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.Events
{
    public class TrackImportFailedEvent : IEvent
    {
        public Exception Exception { get; set; }
        public LocalBook BookInfo { get; }
        public bool NewDownload { get; }
        public DownloadClientItemClientInfo DownloadClientInfo { get;  }
        public string DownloadId { get; }

        public TrackImportFailedEvent(Exception exception, LocalBook bookInfo, bool newDownload, DownloadClientItem downloadClientItem)
        {
            Exception = exception;
            BookInfo = bookInfo;
            NewDownload = newDownload;

            if (downloadClientItem != null)
            {
                DownloadClientInfo = downloadClientItem.DownloadClientInfo;
                DownloadId = downloadClientItem.DownloadId;
            }
        }
    }
}
