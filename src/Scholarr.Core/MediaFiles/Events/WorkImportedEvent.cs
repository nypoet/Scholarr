using System.Collections.Generic;
using Scholarr.Common.Messaging;
using Scholarr.Core.Books;
using Scholarr.Core.Download;

namespace Scholarr.Core.MediaFiles.Events
{
    public class WorkImportedEvent : IEvent
    {
        public Researcher Researcher { get; private set; }
        public Work Work { get; private set; }
        public List<WorkFile> ImportedWorks { get; private set; }
        public List<WorkFile> OldFiles { get; private set; }
        public bool NewDownload { get; private set; }
        public DownloadClientItemClientInfo DownloadClientInfo { get; set; }
        public string DownloadId { get; private set; }

        public WorkImportedEvent(Researcher researcher, Work work, List<WorkFile> importedWorks, List<WorkFile> oldFiles, bool newDownload, DownloadClientItem downloadClientItem)
        {
            Researcher = researcher;
            Work = work;
            ImportedWorks = importedWorks;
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
