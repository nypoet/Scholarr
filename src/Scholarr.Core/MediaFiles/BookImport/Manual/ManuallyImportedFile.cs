using Scholarr.Core.Download.TrackedDownloads;

namespace Scholarr.Core.MediaFiles.BookImport.Manual
{
    public class ManuallyImportedFile
    {
        public TrackedDownload TrackedDownload { get; set; }
        public ImportResult ImportResult { get; set; }
    }
}
