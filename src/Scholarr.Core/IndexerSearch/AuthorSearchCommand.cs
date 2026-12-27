using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.IndexerSearch
{
    public class AuthorSearchCommand : Command
    {
        public int AuthorId { get; set; }

        public override bool SendUpdatesToClient => true;
    }
}
