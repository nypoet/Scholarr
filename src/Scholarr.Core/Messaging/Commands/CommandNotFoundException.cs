using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Messaging.Commands
{
    public class CommandNotFoundException : NzbDroneException
    {
        public CommandNotFoundException(string contract)
            : base("Couldn't find command " + contract)
        {
        }
    }
}
