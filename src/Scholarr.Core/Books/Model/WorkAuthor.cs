using System.Text.Json.Serialization;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    // One author of a work as the paper lists them (#87). Most are not researchers in the library.
    // JsonPropertyName keeps the names /api/v1 has for these
    public class WorkAuthor : ModelBase
    {
        [JsonPropertyName("bookId")]
        public int WorkId { get; set; }

        // 1 is the first author
        public int Position { get; set; }
        public string Name { get; set; }

        // Null when OpenAlex could not tell who the author is
        [JsonPropertyName("foreignAuthorId")]
        public string ForeignResearcherId { get; set; }

        public string Orcid { get; set; }

        // The researcher in the library, if there is one; looked up when read, not stored
        [JsonPropertyName("authorId")]
        public int? ResearcherId { get; set; }

        public bool SameAs(WorkAuthor other)
        {
            return Position == other.Position && Name == other.Name && ForeignResearcherId == other.ForeignResearcherId && Orcid == other.Orcid;
        }
    }
}
