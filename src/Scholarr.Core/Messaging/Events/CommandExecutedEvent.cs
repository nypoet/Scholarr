using Scholarr.Common.Messaging;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Messaging.Events
{
    public class CommandExecutedEvent : IEvent
    {
        public CommandModel Command { get; private set; }

        public CommandExecutedEvent(CommandModel command)
        {
            Command = command;
        }
    }
}
