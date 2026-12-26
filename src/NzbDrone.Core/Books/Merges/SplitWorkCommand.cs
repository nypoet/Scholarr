using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Books.Commands
{
    // Undoes the merge of a preprint into its published paper (#101). Runs alone, as the merge does.
    public class SplitWorkCommand : Command
    {
        public int BookId { get; set; }

        // OpenAlex's ID of the merged preprint
        public string ForeignBookId { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool IsExclusive => true;
    }
}
