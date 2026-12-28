using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.IndexerSearch
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class MissingWorkSearchCommand : Command
    {
        [JsonPropertyName("authorId")]
        public int? ResearcherId { get; set; }

        public override bool SendUpdatesToClient => true;

        public MissingWorkSearchCommand()
        {
        }

        public MissingWorkSearchCommand(int researcherId)
        {
            ResearcherId = researcherId;
        }
    }
}
