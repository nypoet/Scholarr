using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.IndexerSearch
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class WorkSearchCommand : Command
    {
        [JsonPropertyName("bookIds")]
        public List<int> WorkIds { get; set; }

        public override bool SendUpdatesToClient => true;

        public WorkSearchCommand()
        {
        }

        public WorkSearchCommand(List<int> workIds)
        {
            WorkIds = workIds;
        }
    }
}
