using System.Text.Json.Serialization;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class AddWorkOptions : IEmbeddedDocument
    {
        public AddWorkOptions()
        {
            // default in case not set in db
            AddType = WorkAddType.Automatic;
        }

        public WorkAddType AddType { get; set; }

        [JsonPropertyName("searchForNewBook")]
        public bool SearchForNewWork { get; set; }
    }

    public enum WorkAddType
    {
        Automatic,
        Manual
    }
}
