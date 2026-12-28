using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class RefreshWorkCommand : Command
    {
        [JsonPropertyName("bookId")]
        public int? WorkId { get; set; }

        public RefreshWorkCommand()
        {
        }

        public RefreshWorkCommand(int? workId)
        {
            WorkId = workId;
        }

        public override bool SendUpdatesToClient => true;

        public override bool UpdateScheduledTask => !WorkId.HasValue;

        public override string CompletionMessage => "Completed";
    }
}
