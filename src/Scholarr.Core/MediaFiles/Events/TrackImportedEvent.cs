using System.Collections.Generic;
using Scholarr.Common.Messaging;
using Scholarr.Core.Download;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.Events
{
    public class TrackImportedEvent : IEvent
    {
        public LocalWork WorkInfo { get; private set; }
        public WorkFile ImportedWork { get; private set; }
        public List<WorkFile> OldFiles { get; private set; }
        public bool NewDownload { get; private set; }
        public DownloadClientItemClientInfo DownloadClientInfo { get; set; }
        public string DownloadId { get; private set; }

        public TrackImportedEvent(LocalWork workInfo, WorkFile importedWork, List<WorkFile> oldFiles, bool newDownload, DownloadClientItem downloadClientItem)
        {
            WorkInfo = workInfo;
            ImportedWork = importedWork;
            OldFiles = oldFiles;
            NewDownload = newDownload;

            if (downloadClientItem != null)
            {
                DownloadClientInfo = downloadClientItem.DownloadClientInfo;
                DownloadId = downloadClientItem.DownloadId;
            }
        }
    }
}
