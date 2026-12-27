using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Equ;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.Profiles.Qualities;

namespace Scholarr.Core.Books
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class Researcher : Entity<Researcher>
    {
        public Researcher()
        {
            Tags = new HashSet<int>();
            Metadata = new ResearcherMetadata();
        }

        // These correspond to columns in the Researchers table
        [JsonPropertyName("authorMetadataId")]
        public int ResearcherMetadataId { get; set; }

        public string CleanName { get; set; }
        public bool Monitored { get; set; }
        public NewItemMonitorTypes MonitorNewItems { get; set; }
        public ListWorksTypes ListWorks { get; set; }
        public DateTime? LastInfoSync { get; set; }
        public string Path { get; set; }
        public string RootFolderPath { get; set; }
        public DateTime Added { get; set; }
        public int QualityProfileId { get; set; }
        public int MetadataProfileId { get; set; }
        public HashSet<int> Tags { get; set; }
        [MemberwiseEqualityIgnore]
        public AddResearcherOptions AddOptions { get; set; }

        // Dynamically loaded from DB
        [MemberwiseEqualityIgnore]
        public LazyLoaded<ResearcherMetadata> Metadata { get; set; }
        [MemberwiseEqualityIgnore]
        public LazyLoaded<QualityProfile> QualityProfile { get; set; }
        [MemberwiseEqualityIgnore]
        public LazyLoaded<MetadataProfile> MetadataProfile { get; set; }
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("books")]
        public LazyLoaded<List<Work>> Works { get; set; }
        [MemberwiseEqualityIgnore]
        [JsonPropertyName("series")]
        public LazyLoaded<List<Collection>> Collections { get; set; }

        //compatibility properties
        [MemberwiseEqualityIgnore]
        public string Name
        {
            get { return Metadata.Value.Name; } set { Metadata.Value.Name = value; }
        }

        [MemberwiseEqualityIgnore]
        [JsonPropertyName("foreignAuthorId")]
        public string ForeignResearcherId
        {
            get { return Metadata.Value.ForeignResearcherId; } set { Metadata.Value.ForeignResearcherId = value; }
        }

        public override string ToString()
        {
            return string.Format("[{0}][{1}]", Metadata.Value.ForeignResearcherId.NullSafe(), Metadata.Value.Name.NullSafe());
        }

        public override void UseMetadataFrom(Researcher other)
        {
            CleanName = other.CleanName;
        }

        public override void UseDbFieldsFrom(Researcher other)
        {
            Id = other.Id;
            ResearcherMetadataId = other.ResearcherMetadataId;
            Monitored = other.Monitored;
            MonitorNewItems = other.MonitorNewItems;
            ListWorks = other.ListWorks;
            LastInfoSync = other.LastInfoSync;
            Path = other.Path;
            RootFolderPath = other.RootFolderPath;
            Added = other.Added;
            QualityProfileId = other.QualityProfileId;
            QualityProfile = other.QualityProfile;
            MetadataProfileId = other.MetadataProfileId;
            MetadataProfile = other.MetadataProfile;
            Tags = other.Tags;
            AddOptions = other.AddOptions;
        }

        public override void ApplyChanges(Researcher other)
        {
            Path = other.Path;
            QualityProfileId = other.QualityProfileId;
            QualityProfile = other.QualityProfile;
            MetadataProfileId = other.MetadataProfileId;
            MetadataProfile = other.MetadataProfile;

            Works = other.Works;
            Tags = other.Tags;
            AddOptions = other.AddOptions;
            RootFolderPath = other.RootFolderPath;
            Monitored = other.Monitored;
            MonitorNewItems = other.MonitorNewItems;
            ListWorks = other.ListWorks;
        }
    }
}
