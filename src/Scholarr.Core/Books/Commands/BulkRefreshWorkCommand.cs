using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class BulkRefreshWorkCommand : Command
    {
        public BulkRefreshWorkCommand()
        {
        }

        public BulkRefreshWorkCommand(List<int> workIds)
        {
            WorkIds = workIds;
        }

        [JsonPropertyName("bookIds")]
        public List<int> WorkIds { get; set; }

        public override bool SendUpdatesToClient => true;
    }
}
