using Scholarr.Core.Datastore;

namespace Scholarr.Core.Notifications.Paperless
{
    // A PDF that was sent to Paperless-ngx
    public class PaperlessDocument : ModelBase
    {
        public int NotificationId { get; set; }

        // The IDs below mean nothing on another server
        public string Server { get; set; }

        public int WorkId { get; set; }
        public int WorkFileId { get; set; }

        // Paperless takes its time to read a PDF, and gives the document its ID only then
        public string TaskId { get; set; }
        public int? DocumentId { get; set; }
    }
}
