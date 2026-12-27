using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    public class RefreshAuthorCommand : Command
    {
        public int? AuthorId { get; set; }
        public bool IsNewAuthor { get; set; }

        public RefreshAuthorCommand()
        {
        }

        public RefreshAuthorCommand(int? researcherId, bool isNewResearcher = false)
        {
            AuthorId = researcherId;
            IsNewAuthor = isNewResearcher;
        }

        public override bool SendUpdatesToClient => true;

        public override bool UpdateScheduledTask => !AuthorId.HasValue;

        public override string CompletionMessage => "Completed";
    }
}
