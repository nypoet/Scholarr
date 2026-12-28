using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class MoveResearcherCommand : Command
    {
        [JsonPropertyName("authorId")]
        public int ResearcherId { get; set; }

        public string SourcePath { get; set; }
        public string DestinationPath { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }
}
