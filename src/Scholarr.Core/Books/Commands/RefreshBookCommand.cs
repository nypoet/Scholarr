using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    public class RefreshBookCommand : Command
    {
        public int? BookId { get; set; }

        public RefreshBookCommand()
        {
        }

        public RefreshBookCommand(int? workId)
        {
            BookId = workId;
        }

        public override bool SendUpdatesToClient => true;

        public override bool UpdateScheduledTask => !BookId.HasValue;

        public override string CompletionMessage => "Completed";
    }
}
