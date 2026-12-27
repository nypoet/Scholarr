using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Configuration
{
    public class ResetApiKeyCommand : Command
    {
        public override bool SendUpdatesToClient => true;
    }
}
