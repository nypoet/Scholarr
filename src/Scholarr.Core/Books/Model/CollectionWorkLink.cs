using System.Text.Json.Serialization;
using Equ;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    public class CollectionWorkLink : Entity<CollectionWorkLink>
    {
        public string Position { get; set; }
        public int SeriesPosition { get; set; }
        public int SeriesId { get; set; }
        public int BookId { get; set; }
        public bool IsPrimary { get; set; }

        [MemberwiseEqualityIgnore]
        public LazyLoaded<Collection> Series { get; set; }

        // /api/v1 sends this class with an author, where it stays "book"
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("book")]
        public LazyLoaded<Work> Work { get; set; }

        public override void UseMetadataFrom(CollectionWorkLink other)
        {
            Position = other.Position;
            SeriesPosition = other.SeriesPosition;
            IsPrimary = other.IsPrimary;
        }

        public override void UseDbFieldsFrom(CollectionWorkLink other)
        {
            Id = other.Id;
            SeriesId = other.SeriesId;
            BookId = other.BookId;
        }
    }
}
