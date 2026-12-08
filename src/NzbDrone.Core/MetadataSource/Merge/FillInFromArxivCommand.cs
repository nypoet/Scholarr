using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.MetadataSource.Merge
{
    // Asks arXiv about a researcher's works that have an arXiv copy; queued after each refresh
    public class FillInFromArxivCommand : Command
    {
        public int AuthorId { get; set; }

        public FillInFromArxivCommand()
        {
        }

        public FillInFromArxivCommand(int authorId)
        {
            AuthorId = authorId;
        }

        public override string CompletionMessage => null;
    }
}
