using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class MonitoringOptions : IEmbeddedDocument
    {
        public MonitoringOptions()
        {
            WorksToMonitor = new List<string>();
        }

        public MonitorTypes Monitor { get; set; }

        [JsonPropertyName("booksToMonitor")]
        public List<string> WorksToMonitor { get; set; }

        public bool Monitored { get; set; }
    }
}
