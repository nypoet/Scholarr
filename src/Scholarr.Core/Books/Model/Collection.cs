using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json.Serialization;
using Equ;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    [DebuggerDisplay("{GetType().FullName} ID = {Id} [{ForeignSeriesId}][{Title}]")]
    public class Collection : Entity<Collection>
    {
        [JsonPropertyName("foreignSeriesId")]
        public string ForeignCollectionId { get; set; }

        public string Title { get; set; }
        public string Description { get; set; }
        public bool Numbered { get; set; }
        public int WorkCount { get; set; }
        public int PrimaryWorkCount { get; set; }

        [MemberwiseEqualityIgnore]
        public LazyLoaded<List<CollectionWorkLink>> LinkItems { get; set; }

        [MemberwiseEqualityIgnore]
        [JsonPropertyName("books")]
        public LazyLoaded<List<Work>> Works { get; set; }

        // A placeholder used in refresh only
        [JsonPropertyName("foreignAuthorId")]
        public string ForeignResearcherId { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", ForeignCollectionId.NullSafe(), Title.NullSafe());
        }

        public override void UseMetadataFrom(Collection other)
        {
            ForeignCollectionId = other.ForeignCollectionId;
            Title = other.Title;
            Description = other.Description;
            Numbered = other.Numbered;
            WorkCount = other.WorkCount;
            PrimaryWorkCount = other.PrimaryWorkCount;
        }

        public override void UseDbFieldsFrom(Collection other)
        {
            Id = other.Id;
        }
    }
}
