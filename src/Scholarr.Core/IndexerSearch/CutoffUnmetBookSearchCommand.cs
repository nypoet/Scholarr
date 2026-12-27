using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.IndexerSearch
{
    public class CutoffUnmetBookSearchCommand : Command
    {
        public int? AuthorId { get; set; }

        public override bool SendUpdatesToClient => true;

        public CutoffUnmetBookSearchCommand()
        {
        }

        public CutoffUnmetBookSearchCommand(int researcherId)
        {
            AuthorId = researcherId;
        }
    }
}
