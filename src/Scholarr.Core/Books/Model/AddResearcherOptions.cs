using System.Text.Json.Serialization;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class AddResearcherOptions : MonitoringOptions
    {
        [JsonPropertyName("searchForMissingBooks")]
        public bool SearchForMissingWorks { get; set; }
    }
}
