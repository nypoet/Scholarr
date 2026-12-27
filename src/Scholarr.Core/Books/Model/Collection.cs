using System.Collections.Generic;
using System.Diagnostics;
using Equ;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Books
{
    [DebuggerDisplay("{GetType().FullName} ID = {Id} [{ForeignSeriesId}][{Title}]")]
    public class Collection : Entity<Collection>
    {
        public string ForeignSeriesId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public bool Numbered { get; set; }
        public int WorkCount { get; set; }
        public int PrimaryWorkCount { get; set; }

        [MemberwiseEqualityIgnore]
        public LazyLoaded<List<CollectionWorkLink>> LinkItems { get; set; }

        [MemberwiseEqualityIgnore]
        public LazyLoaded<List<Work>> Books { get; set; }

        // A placeholder used in refresh only
        public string ForeignAuthorId { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", ForeignSeriesId.NullSafe(), Title.NullSafe());
        }

        public override void UseMetadataFrom(Collection other)
        {
            ForeignSeriesId = other.ForeignSeriesId;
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
