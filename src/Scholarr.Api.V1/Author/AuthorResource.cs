using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MediaCover;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Author
{
    public class AuthorResource : RestResource
    {
        //Todo: Sorters should be done completely on the client
        //Todo: Is there an easy way to keep IgnoreArticlesWhenSorting in sync between, Series, History, Missing?
        //Todo: We should get the entire Profile instead of ID and Name separately
        [JsonIgnore]
        public int AuthorMetadataId { get; set; }
        public ResearcherStatusType Status { get; set; }

        public bool Ended => Status == ResearcherStatusType.Ended;

        public string AuthorName { get; set; }
        public string AuthorNameLastFirst { get; set; }
        public string ForeignAuthorId { get; set; }
        public string TitleSlug { get; set; }
        public string Overview { get; set; }
        public string Disambiguation { get; set; }
        public int? CitationCount { get; set; }
        public int? HIndex { get; set; }
        public int? I10Index { get; set; }
        public List<Links> Links { get; set; }

        public Work NextBook { get; set; }
        public Work LastBook { get; set; }

        public List<MediaCover> Images { get; set; }

        public string RemotePoster { get; set; }

        //View & Edit
        public string Path { get; set; }
        public int QualityProfileId { get; set; }
        public int MetadataProfileId { get; set; }

        //Editing Only
        public bool Monitored { get; set; }
        public NewItemMonitorTypes MonitorNewItems { get; set; }
        public ListWorksTypes ListWorks { get; set; }

        public string RootFolderPath { get; set; }
        public string Folder { get; set; }
        public List<string> Genres { get; set; }
        public string CleanName { get; set; }
        public string SortName { get; set; }
        public string SortNameLastFirst { get; set; }

        public HashSet<int> Tags { get; set; }
        public DateTime Added { get; set; }
        public AddResearcherOptions AddOptions { get; set; }
        public Ratings Ratings { get; set; }

        public AuthorStatisticsResource Statistics { get; set; }
    }

    public static class AuthorResourceMapper
    {
        public static AuthorResource ToResource(this Scholarr.Core.Books.Researcher model)
        {
            if (model == null)
            {
                return null;
            }

            return new AuthorResource
            {
                Id = model.Id,
                AuthorMetadataId = model.ResearcherMetadataId,

                AuthorName = model.Name,
                AuthorNameLastFirst = model.Metadata.Value.NameLastFirst,

                //AlternateTitles
                SortName = model.Metadata.Value.SortName,
                SortNameLastFirst = model.Metadata.Value.SortNameLastFirst,

                Status = model.Metadata.Value.Status,
                Overview = model.Metadata.Value.Overview,
                Disambiguation = model.Metadata.Value.Disambiguation,
                CitationCount = model.Metadata.Value.CitationCount,
                HIndex = model.Metadata.Value.HIndex,
                I10Index = model.Metadata.Value.I10Index,

                Images = model.Metadata.Value.Images.JsonClone(),

                Path = model.Path,
                QualityProfileId = model.QualityProfileId,
                MetadataProfileId = model.MetadataProfileId,
                Links = model.Metadata.Value.Links,

                Monitored = model.Monitored,
                MonitorNewItems = model.MonitorNewItems,
                ListWorks = model.ListWorks,

                CleanName = model.CleanName,
                ForeignAuthorId = model.Metadata.Value.ForeignResearcherId,
                TitleSlug = model.Metadata.Value.TitleSlug,

                // Root folder path is now calculated from the researcher path
                // RootFolderPath = model.RootFolderPath,
                Genres = model.Metadata.Value.Genres,
                Tags = model.Tags,
                Added = model.Added,
                AddOptions = model.AddOptions,
                Ratings = model.Metadata.Value.Ratings,

                Statistics = new AuthorStatisticsResource()
            };
        }

        public static Scholarr.Core.Books.Researcher ToModel(this AuthorResource resource)
        {
            if (resource == null)
            {
                return null;
            }

            return new Scholarr.Core.Books.Researcher
            {
                Id = resource.Id,

                Metadata = new Scholarr.Core.Books.ResearcherMetadata
                {
                    ForeignResearcherId = resource.ForeignAuthorId,
                    TitleSlug = resource.TitleSlug,
                    Name = resource.AuthorName,
                    NameLastFirst = resource.AuthorNameLastFirst,
                    SortName = resource.SortName,
                    SortNameLastFirst = resource.SortNameLastFirst,
                    Status = resource.Status,
                    Overview = resource.Overview,
                    Links = resource.Links,
                    Images = resource.Images,
                    Genres = resource.Genres,
                    Ratings = resource.Ratings,
                },

                //AlternateTitles
                Path = resource.Path,
                QualityProfileId = resource.QualityProfileId,
                MetadataProfileId = resource.MetadataProfileId,

                Monitored = resource.Monitored,
                MonitorNewItems = resource.MonitorNewItems,
                ListWorks = resource.ListWorks,

                CleanName = resource.CleanName,
                RootFolderPath = resource.RootFolderPath,

                Tags = resource.Tags,
                Added = resource.Added,
                AddOptions = resource.AddOptions
            };
        }

        public static Scholarr.Core.Books.Researcher ToModel(this AuthorResource resource, Scholarr.Core.Books.Researcher researcher)
        {
            var updatedResearcher = resource.ToModel();

            researcher.ApplyChanges(updatedResearcher);

            return researcher;
        }

        public static List<AuthorResource> ToResource(this IEnumerable<Scholarr.Core.Books.Researcher> researcher)
        {
            return researcher.Select(ToResource).ToList();
        }

        public static List<Scholarr.Core.Books.Researcher> ToModel(this IEnumerable<AuthorResource> resources)
        {
            return resources.Select(ToModel).ToList();
        }
    }
}
