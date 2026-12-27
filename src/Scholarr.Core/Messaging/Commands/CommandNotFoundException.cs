using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Messaging.Commands
{
    public class CommandNotFoundException : ScholarrException
    {
        public CommandNotFoundException(string contract)
            : base("Couldn't find command " + contract)
        {
        }
    }
}
