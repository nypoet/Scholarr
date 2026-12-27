using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Blocklisting
{
    public class ClearBlocklistCommand : Command
    {
        public override bool SendUpdatesToClient => true;
    }
}
