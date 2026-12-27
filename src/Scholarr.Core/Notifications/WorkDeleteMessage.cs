using Scholarr.Core.Books;

namespace Scholarr.Core.Notifications
{
    public class WorkDeleteMessage
    {
        public string Message { get; set; }
        public Work Work { get; set; }
        public bool DeletedFiles { get; set; }
        public string DeletedFilesMessage { get; set; }

        public override string ToString()
        {
            return Message;
        }

        public WorkDeleteMessage(Work work, bool deleteFiles)
        {
            Work = work;
            DeletedFiles = deleteFiles;
            DeletedFilesMessage = DeletedFiles ?
                "Book removed and all files were deleted" :
                "Book removed, files were not deleted";
            Message = work.Title + " - " + DeletedFilesMessage;
        }
    }
}
