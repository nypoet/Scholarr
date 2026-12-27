using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Notifications
{
    public class WorkFileDeleteMessage
    {
        public string Message { get; set; }
        public Work Work { get; set; }
        public WorkFile WorkFile { get; set; }

        public DeleteMediaFileReason Reason { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
