using System.Collections.Generic;
using Scholarr.Common.Disk;

namespace Scholarr.Core.Download
{
    public class DownloadClientInfo
    {
        public DownloadClientInfo()
        {
            OutputRootFolders = new List<OsPath>();
        }

        public bool IsLocalhost { get; set; }
        public bool RemovesCompletedDownloads { get; set; }
        public List<OsPath> OutputRootFolders { get; set; }
    }
}
