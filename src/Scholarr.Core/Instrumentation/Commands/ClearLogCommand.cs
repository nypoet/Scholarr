using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Instrumentation.Commands
{
    public class ClearLogCommand : Command
    {
        public override bool SendUpdatesToClient => true;
    }
}
