using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class RefreshResearcherCommand : Command
    {
        [JsonPropertyName("authorId")]
        public int? ResearcherId { get; set; }

        [JsonPropertyName("isNewAuthor")]
        public bool IsNewResearcher { get; set; }

        public RefreshResearcherCommand()
        {
        }

        public RefreshResearcherCommand(int? researcherId, bool isNewResearcher = false)
        {
            ResearcherId = researcherId;
            IsNewResearcher = isNewResearcher;
        }

        public override bool SendUpdatesToClient => true;

        public override bool UpdateScheduledTask => !ResearcherId.HasValue;

        public override string CompletionMessage => "Completed";
    }
}
