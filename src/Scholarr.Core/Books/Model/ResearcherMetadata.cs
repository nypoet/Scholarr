using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class ResearcherMetadata : Entity<ResearcherMetadata>
    {
        public ResearcherMetadata()
        {
            Images = new List<MediaCover.MediaCover>();
            Genres = new List<string>();
            Links = new List<Links>();
            Aliases = new List<string>();
            Ratings = new Ratings();
        }

        [JsonPropertyName("foreignAuthorId")]
        public string ForeignResearcherId { get; set; }

        public string TitleSlug { get; set; }
        public string Name { get; set; }
        public string SortName { get; set; }
        public string NameLastFirst { get; set; }
        public string SortNameLastFirst { get; set; }
        public List<string> Aliases { get; set; }
        public string Overview { get; set; }
        public string Disambiguation { get; set; }
        public string Gender { get; set; }
        public string Hometown { get; set; }
        public DateTime? Born { get; set; }
        public DateTime? Died { get; set; }
        public ResearcherStatusType Status { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public List<Links> Links { get; set; }
        public List<string> Genres { get; set; }
        public Ratings Ratings { get; set; }

        // OpenAlex's own totals over all of the researcher's papers (#59). Empty until the first refresh
        public int? CitationCount { get; set; }
        public int? HIndex { get; set; }
        public int? I10Index { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", ForeignResearcherId, Name.NullSafe());
        }

        // The author list of a paper only has names and IDs. Saving a researcher from one must not
        // clear what their full OpenAlex record filled in.
        public void KeepRecordDetailsFrom(ResearcherMetadata saved)
        {
            if (CitationCount.HasValue)
            {
                return;
            }

            Disambiguation ??= saved.Disambiguation;
            CitationCount = saved.CitationCount;
            HIndex = saved.HIndex;
            I10Index = saved.I10Index;
        }

        public override void UseMetadataFrom(ResearcherMetadata other)
        {
            ForeignResearcherId = other.ForeignResearcherId;
            TitleSlug = other.TitleSlug;
            Name = other.Name;
            NameLastFirst = other.NameLastFirst;
            SortName = other.SortName;
            SortNameLastFirst = other.SortNameLastFirst;
            Aliases = other.Aliases;
            Overview = other.Overview.IsNullOrWhiteSpace() ? Overview : other.Overview;
            Disambiguation = other.Disambiguation;
            Gender = other.Gender;
            Hometown = other.Hometown;
            Born = other.Born;
            Died = other.Died;
            Status = other.Status;
            Images = other.Images.Any() ? other.Images : Images;
            Links = other.Links;
            Genres = other.Genres;
            CitationCount = other.CitationCount;
            HIndex = other.HIndex;
            I10Index = other.I10Index;
            Ratings = other.Ratings.Votes > 0 ? other.Ratings : Ratings;
        }
    }
}
