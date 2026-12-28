using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MediaFiles.Commands
{
    // Queued after anything that can change a paper's details, such as a refresh (#154). Runs alone,
    // so that a change saved meanwhile isn't missed: it would queue this again, and a command that
    // is running already isn't queued twice.
    public class UpdatePdfDetailsCommand : Command
    {
        public override bool RequiresDiskAccess => true;
        public override bool IsExclusive => true;

        public override string CompletionMessage => null;
    }
}
