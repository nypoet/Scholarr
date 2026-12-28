using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // Files works under another of their library researchers (#95)
    // JsonPropertyName keeps the names /api/v1 has for these
    public class MoveWorksCommand : Command
    {
        [JsonPropertyName("bookIds")]
        public List<int> WorkIds { get; set; } = new ();

        [JsonPropertyName("authorId")]
        public int ResearcherId { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }
}
