using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.IndexerSearch
{
    public class MissingBookSearchCommand : Command
    {
        public int? AuthorId { get; set; }

        public override bool SendUpdatesToClient => true;

        public MissingBookSearchCommand()
        {
        }

        public MissingBookSearchCommand(int researcherId)
        {
            AuthorId = researcherId;
        }
    }
}
