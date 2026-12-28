using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MediaFiles.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class RenameResearcherCommand : Command
    {
        [JsonPropertyName("authorIds")]
        public List<int> ResearcherIds { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;

        public RenameResearcherCommand()
        {
            ResearcherIds = new List<int>();
        }
    }
}
