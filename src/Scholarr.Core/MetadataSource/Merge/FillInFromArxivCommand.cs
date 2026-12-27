using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MetadataSource.Merge
{
    // Asks arXiv about a researcher's works that have an arXiv copy; queued after each refresh
    public class FillInFromArxivCommand : Command
    {
        public int AuthorId { get; set; }

        public FillInFromArxivCommand()
        {
        }

        public FillInFromArxivCommand(int researcherId)
        {
            AuthorId = researcherId;
        }

        public override string CompletionMessage => null;
    }
}
