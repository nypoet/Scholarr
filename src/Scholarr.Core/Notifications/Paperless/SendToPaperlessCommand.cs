using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Notifications.Paperless
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class SendToPaperlessCommand : Command
    {
        [JsonPropertyName("bookIds")]
        public List<int> WorkIds { get; set; } = new ();

        // The connection under Settings > Connect
        public int NotificationId { get; set; }

        public override bool SendUpdatesToClient => true;
    }
}
