using Scholarr.Core.Books;

namespace Scholarr.Core.Notifications
{
    public class ResearcherDeleteMessage
    {
        public string Message { get; set; }
        public Researcher Researcher { get; set; }
        public bool DeletedFiles { get; set; }
        public string DeletedFilesMessage { get; set; }

        public override string ToString()
        {
            return Message;
        }

        public ResearcherDeleteMessage(Researcher researcher, bool deleteFiles)
        {
            Researcher = researcher;
            DeletedFiles = deleteFiles;
            DeletedFilesMessage = DeletedFiles ?
                "Researcher removed and all files were deleted" :
                "Researcher removed, files were not deleted";
            Message = researcher.Name + " - " + DeletedFilesMessage;
        }
    }
}
