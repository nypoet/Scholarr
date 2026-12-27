using Scholarr.Core.Download.TrackedDownloads;

namespace Scholarr.Core.MediaFiles.WorkImport.Manual
{
    public class ManuallyImportedFile
    {
        public TrackedDownload TrackedDownload { get; set; }
        public ImportResult ImportResult { get; set; }
    }
}
