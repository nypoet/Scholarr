using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Download;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Notifications
{
    public class WorkDownloadMessage
    {
        public string Message { get; set; }
        public Researcher Researcher { get; set; }
        public Work Work { get; set; }
        public List<WorkFile> BookFiles { get; set; }
        public List<WorkFile> OldFiles { get; set; }
        public DownloadClientItemClientInfo DownloadClientInfo { get; set; }
        public string DownloadId { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
