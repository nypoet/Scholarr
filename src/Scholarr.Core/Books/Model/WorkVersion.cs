using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Equ;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class WorkVersion : Entity<WorkVersion>
    {
        public WorkVersion()
        {
            Overview = string.Empty;
            Images = new List<MediaCover.MediaCover>();
            Links = new List<Links>();
            Ratings = new Ratings();
        }

        // These correspond to columns in the WorkVersions table
        // These are metadata entries
        [JsonPropertyName("bookId")]
        public int WorkId { get; set; }

        [JsonPropertyName("foreignEditionId")]
        public string ForeignVersionId { get; set; }

        public string TitleSlug { get; set; }
        public string Isbn13 { get; set; }
        public string Asin { get; set; }
        public string Title { get; set; }
        public string Language { get; set; }
        public string Overview { get; set; }
        public string Format { get; set; }
        public bool IsEbook { get; set; }
        public string Disambiguation { get; set; }
        public string Publisher { get; set; }
        public int PageCount { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public List<Links> Links { get; set; }
        public Ratings Ratings { get; set; }

        // Each Version is one copy of the work (#62): which version it is, and where to get it
        public VersionType VersionType { get; set; }
        public int? ArxivVersion { get; set; }
        public string PdfUrl { get; set; }
        public string License { get; set; }
        public bool IsOpenAccess { get; set; }

        // These are Scholarr generated/config
        public bool Monitored { get; set; }
        public bool ManualAdd { get; set; }

        // These are dynamically queried from other tables
        // /api/v1 sends this class with an author, where it stays "book"
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("book")]
        public LazyLoaded<Work> Work { get; set; }
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("bookFiles")]
        public LazyLoaded<List<WorkFile>> WorkFiles { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", ForeignVersionId, Title.NullSafe());
        }

        public override void UseMetadataFrom(WorkVersion other)
        {
            ForeignVersionId = other.ForeignVersionId;
            TitleSlug = other.TitleSlug;
            Isbn13 = other.Isbn13;
            Asin = other.Asin;
            Title = other.Title;
            Language = other.Language;
            Overview = other.Overview.IsNullOrWhiteSpace() ? Overview : other.Overview;
            Format = other.Format;
            IsEbook = other.IsEbook;
            Disambiguation = other.Disambiguation;
            Publisher = other.Publisher;
            PageCount = other.PageCount;
            Images = other.Images.Any() ? other.Images : Images;
            Links = other.Links;
            Ratings = other.Ratings;
            VersionType = other.VersionType;
            License = other.License;
            IsOpenAccess = other.IsOpenAccess;

            // OpenAlex does not know the arXiv version; the arXiv fill-in job sets it, its date and its PDF link
            ReleaseDate = other.ArxivVersion == null && ArxivVersion != null ? ReleaseDate ?? other.ReleaseDate : other.ReleaseDate;
            ArxivVersion = other.ArxivVersion ?? ArxivVersion;
            PdfUrl = other.ArxivVersion == null && ArxivVersion != null ? PdfUrl : other.PdfUrl;
        }

        public override void UseDbFieldsFrom(WorkVersion other)
        {
            Id = other.Id;
            WorkId = other.WorkId;
            Work = other.Work;
            Monitored = other.Monitored;
            ManualAdd = other.ManualAdd;
        }

        public override void ApplyChanges(WorkVersion other)
        {
            ForeignVersionId = other.ForeignVersionId;
            Monitored = other.Monitored;
        }
    }
}
