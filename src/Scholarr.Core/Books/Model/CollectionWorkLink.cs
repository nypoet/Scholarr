using System.Text.Json.Serialization;
using Equ;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class CollectionWorkLink : Entity<CollectionWorkLink>
    {
        public string Position { get; set; }

        [JsonPropertyName("seriesPosition")]
        public int CollectionPosition { get; set; }

        [JsonPropertyName("seriesId")]
        public int CollectionId { get; set; }

        [JsonPropertyName("bookId")]
        public int WorkId { get; set; }

        public bool IsPrimary { get; set; }

        [MemberwiseEqualityIgnore]
        [JsonPropertyName("series")]
        public LazyLoaded<Collection> Collection { get; set; }

        // /api/v1 sends this class with an author, where it stays "book"
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("book")]
        public LazyLoaded<Work> Work { get; set; }

        public override void UseMetadataFrom(CollectionWorkLink other)
        {
            Position = other.Position;
            CollectionPosition = other.CollectionPosition;
            IsPrimary = other.IsPrimary;
        }

        public override void UseDbFieldsFrom(CollectionWorkLink other)
        {
            Id = other.Id;
            CollectionId = other.CollectionId;
            WorkId = other.WorkId;
        }
    }
}
