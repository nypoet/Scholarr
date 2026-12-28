using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class BulkRefreshResearcherCommand : Command
    {
        public BulkRefreshResearcherCommand()
        {
        }

        public BulkRefreshResearcherCommand(List<int> researcherIds, bool areNewResearchers = false)
        {
            ResearcherIds = researcherIds;
            AreNewResearchers = areNewResearchers;
        }

        [JsonPropertyName("authorIds")]
        public List<int> ResearcherIds { get; set; }

        [JsonPropertyName("areNewAuthors")]
        public bool AreNewResearchers { get; set; }

        public override bool SendUpdatesToClient => true;

        public override bool UpdateScheduledTask => false;
    }
}
