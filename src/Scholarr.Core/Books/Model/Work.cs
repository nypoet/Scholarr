using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json.Serialization;
using Equ;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Books
{
    [DebuggerDisplay("{GetType().FullName} ID = {Id} [{ForeignBookId}][{Title}]")]
    public class Work : Entity<Work>
    {
        public Work()
        {
            Links = new List<Links>();
            Genres = new List<string>();
            RelatedBooks = new List<int>();
            Ratings = new Ratings();
            Researcher = new Researcher();
            AddOptions = new AddWorkOptions();
            MetadataSources = new Dictionary<string, string>();
        }

        // These correspond to columns in the Books table
        // These are metadata entries
        public int AuthorMetadataId { get; set; }
        public string ForeignBookId { get; set; }
        public string ForeignEditionId { get; set; }
        public string TitleSlug { get; set; }
        public string Title { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public List<Links> Links { get; set; }
        public List<string> Genres { get; set; }

        // OpenAlex work type: article, conference-paper, preprint, book-chapter, erratum ...
        public string WorkType { get; set; }
        public List<int> RelatedBooks { get; set; }
        public Ratings Ratings { get; set; }

        // Paper fields (docs/metadata-mapping.md). DOI is lower-case and bare ("10.1109/tit.2005.862083"),
        // the arXiv ID has no version ("2511.02864"), the venue ID is a bare OpenAlex source ID ("S…")
        public string Doi { get; set; }
        public string ArxivId { get; set; }
        public string VenueId { get; set; }
        public string VenueName { get; set; }
        public int CitationCount { get; set; }
        public bool IsRetracted { get; set; }

        // OpenAlex's open_access.oa_status: gold, diamond, green, hybrid, bronze or closed
        public string OpenAccessStatus { get; set; }

        // OpenAlex left out some of the authors of a very long list
        public bool WorkAuthorsTruncated { get; set; }

        // Fields filled by a provider other than OpenAlex: field name -> provider ("overview" -> "Crossref")
        public Dictionary<string, string> MetadataSources { get; set; }
        public DateTime? LastSearchTime { get; set; }

        // The work's citation key; given once and never changed (#89)
        public string Citekey { get; set; }

        // The figure on the paper's card (#125): null is the automatic choice, 0 is none, and the
        // rest count the good figures in the PDF from 1
        public int? Figure { get; set; }

        // These are Scholarr generated/config
        public string CleanTitle { get; set; }
        public bool Monitored { get; set; }
        public bool AnyEditionOk { get; set; }
        public DateTime? LastInfoSync { get; set; }
        public DateTime Added { get; set; }
        [MemberwiseEqualityIgnore]
        public AddWorkOptions AddOptions { get; set; }

        // These are dynamically queried from other tables
        [MemberwiseEqualityIgnore]
        public LazyLoaded<ResearcherMetadata> AuthorMetadata { get; set; }
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("author")] // its name in /api/v1
        public LazyLoaded<Researcher> Researcher { get; set; }
        [MemberwiseEqualityIgnore]
        public LazyLoaded<List<WorkVersion>> Editions { get; set; }
        [MemberwiseEqualityIgnore]
        public LazyLoaded<List<WorkFile>> BookFiles { get; set; }
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("seriesLinks")] // its name in /api/v1
        public LazyLoaded<List<CollectionWorkLink>> CollectionLinks { get; set; }

        // Every author, in the paper's order. Researcher above is the one the work is filed under
        [MemberwiseEqualityIgnore]
        public LazyLoaded<List<WorkAuthor>> WorkAuthors { get; set; }

        //compatibility properties with old version of Book
        [MemberwiseEqualityIgnore]
        [JsonIgnore]
        public int AuthorId
        {
            get { return Researcher?.Value?.Id ?? 0; } set { Researcher.Value.Id = value; }
        }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", ForeignBookId, Title.NullSafe());
        }

        public override void UseMetadataFrom(Work other)
        {
            ForeignBookId = other.ForeignBookId;
            ForeignEditionId = other.ForeignEditionId;
            TitleSlug = other.TitleSlug;
            Title = other.Title;
            ReleaseDate = other.ReleaseDate;
            Links = other.Links;
            Genres = other.Genres;
            WorkType = other.WorkType;
            Doi = other.Doi;
            ArxivId = other.ArxivId;
            VenueId = other.VenueId;
            VenueName = other.VenueName;
            CitationCount = other.CitationCount;
            IsRetracted = other.IsRetracted;
            OpenAccessStatus = other.OpenAccessStatus;
            WorkAuthorsTruncated = other.WorkAuthorsTruncated;
            MetadataSources = other.MetadataSources;
            RelatedBooks = other.RelatedBooks;
            Ratings = other.Ratings;
            CleanTitle = other.CleanTitle;

            // A provider that sends no authors must not erase the stored ones
            if (other.WorkAuthors?.IsLoaded == true && other.WorkAuthors.Value?.Count > 0)
            {
                WorkAuthors = other.WorkAuthors;
            }
        }

        public override void UseDbFieldsFrom(Work other)
        {
            Id = other.Id;
            AuthorMetadataId = other.AuthorMetadataId;
            Monitored = other.Monitored;
            AnyEditionOk = other.AnyEditionOk;
            LastInfoSync = other.LastInfoSync;
            LastSearchTime = other.LastSearchTime;
            Added = other.Added;
            AddOptions = other.AddOptions;
            Citekey = other.Citekey;
            Figure = other.Figure;
        }

        public override void ApplyChanges(Work other)
        {
            ForeignBookId = other.ForeignBookId;
            ForeignEditionId = other.ForeignEditionId;
            AddOptions = other.AddOptions;
            Monitored = other.Monitored;
            AnyEditionOk = other.AnyEditionOk;
        }
    }
}
