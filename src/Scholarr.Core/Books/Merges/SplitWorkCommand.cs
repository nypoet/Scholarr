using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // Undoes the merge of a preprint into its published paper (#101). Runs alone, as the merge does.
    // JsonPropertyName keeps the names /api/v1 has for these
    public class SplitWorkCommand : Command
    {
        [JsonPropertyName("bookId")]
        public int WorkId { get; set; }

        // OpenAlex's ID of the merged preprint
        [JsonPropertyName("foreignBookId")]
        public string ForeignWorkId { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool IsExclusive => true;
    }
}
