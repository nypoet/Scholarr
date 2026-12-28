using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.Calendar;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MediaCover;
using Scholarr.Http.REST;
using Swashbuckle.AspNetCore.Annotations;

namespace Scholarr.Api.V1.Books
{
    public class BookResource : RestResource
    {
        public string Title { get; set; }
        public string AuthorTitle { get; set; }
        public string SeriesTitle { get; set; }
        public string Disambiguation { get; set; }
        public string Overview { get; set; }
        public int AuthorId { get; set; }
        public string ForeignBookId { get; set; }
        public string ForeignEditionId { get; set; }
        public string TitleSlug { get; set; }
        public bool Monitored { get; set; }
        public bool AnyEditionOk { get; set; }
        public Ratings Ratings { get; set; }
        public DateTime? ReleaseDate { get; set; }
        public int PageCount { get; set; }
        public List<string> Genres { get; set; }
        public string WorkType { get; set; }

        // Paper fields (docs/metadata-mapping.md)
        public string Doi { get; set; }
        public string ArxivId { get; set; }
        public string VenueId { get; set; }
        public string VenueName { get; set; }
        public string Volume { get; set; }
        public string Issue { get; set; }
        public string Pages { get; set; }
        public int CitationCount { get; set; }
        public bool IsRetracted { get; set; }
        public string OpenAccessStatus { get; set; }
        public string Citekey { get; set; }

        // Of the version Scholarr follows; missing when the versions were not loaded
        public VersionType? VersionType { get; set; }

        // Every author in the paper's order; Author is the researcher the work is filed under
        public List<WorkAuthorResource> Authors { get; set; }
        public bool AuthorsTruncated { get; set; }
        public AuthorResource Author { get; set; }
        public List<MediaCover> Images { get; set; }
        public List<Links> Links { get; set; }
        public BookStatisticsResource Statistics { get; set; }
        public DateTime? Added { get; set; }
        public AddWorkOptions AddOptions { get; set; }

        // A figure from the paper's PDF, for its card (#121)
        public string FigureUrl { get; set; }
        public string RemoteCover { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public List<EditionResource> Editions { get; set; }

        // Preprints that OpenAlex lists as works of their own, merged into this one (#100)
        public List<MergedPreprintResource> MergedPreprints { get; set; }

        // The days the calendar lists the work on; only sent by the calendar, when asked for (#114)
        public List<CalendarEntryResource> CalendarEntries { get; set; }

        //Hiding this so people don't think its usable (only used to set the initial state)
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        [SwaggerIgnore]
        public bool Grabbed { get; set; }
    }

    public class MergedPreprintResource
    {
        public string ForeignBookId { get; set; }
        public string Title { get; set; }
        public DateTime? ReleaseDate { get; set; }
    }

    public static class BookResourceMapper
    {
        // Works refreshed before #43 still have their DOI and arXiv ID as links; they are sent as fields now
        private static readonly HashSet<string> IdentifierLinks = new () { "DOI", "arXiv" };

        public static BookResource ToResource(this Work model)
        {
            if (model == null)
            {
                return null;
            }

            var selectedWorkVersion = model.Versions?.Value.Where(x => x.Monitored).SingleOrDefault();

            var title = selectedWorkVersion?.Title ?? model.Title;
            var researcherTitle = $"{model.Researcher?.Value?.Metadata?.Value?.SortNameLastFirst} {title}";

            var collectionLinks = model.CollectionLinks?.Value?.OrderBy(x => x.CollectionPosition);
            var collectionTitle = collectionLinks?.Select(x => x?.Collection?.Value?.Title + (x?.Position.IsNotNullOrWhiteSpace() ?? false ? $" #{x.Position}" : string.Empty)).ConcatToString("; ");

            return new BookResource
            {
                Id = model.Id,
                AuthorId = model.ResearcherId,
                ForeignBookId = model.ForeignWorkId,
                ForeignEditionId = model.Versions?.Value?.SingleOrDefault(x => x.Monitored)?.ForeignVersionId,
                TitleSlug = model.TitleSlug,
                Monitored = model.Monitored,
                AnyEditionOk = model.AnyVersionOk,
                ReleaseDate = model.ReleaseDate,
                PageCount = selectedWorkVersion?.PageCount ?? 0,
                Genres = model.Genres,
                WorkType = model.WorkType,
                Doi = model.Doi,
                ArxivId = model.ArxivId,
                VenueId = model.VenueId,
                VenueName = model.VenueName,
                Volume = model.Volume,
                Issue = model.Issue,
                Pages = model.Pages,
                CitationCount = model.CitationCount,
                IsRetracted = model.IsRetracted,
                OpenAccessStatus = model.OpenAccessStatus,
                Citekey = model.Citekey,
                VersionType = selectedWorkVersion?.VersionType,
                Authors = model.WorkAuthors?.Value.ToResource(),
                AuthorsTruncated = model.WorkAuthorsTruncated,
                Title = title,
                AuthorTitle = researcherTitle,
                SeriesTitle = collectionTitle,
                Disambiguation = selectedWorkVersion?.Disambiguation,
                Images = selectedWorkVersion?.Images ?? new List<MediaCover>(),
                Links = model.Links.Where(l => !IdentifierLinks.Contains(l.Name)).Concat(selectedWorkVersion?.Links ?? new List<Links>()).ToList(),
                Ratings = selectedWorkVersion?.Ratings ?? new Ratings(),
                Added = model.Added,
                LastSearchTime = model.LastSearchTime
            };
        }

        public static Work ToModel(this BookResource resource)
        {
            if (resource == null)
            {
                return null;
            }

            var researcher = resource.Author?.ToModel() ?? new Scholarr.Core.Books.Researcher();

            return new Work
            {
                Id = resource.Id,
                ForeignWorkId = resource.ForeignBookId,
                ForeignVersionId = resource.ForeignEditionId,
                TitleSlug = resource.TitleSlug,
                Title = resource.Title,
                Monitored = resource.Monitored,
                AnyVersionOk = resource.AnyEditionOk,
                Versions = resource.Editions?.ToModel() ?? new List<WorkVersion>(),
                AddOptions = resource.AddOptions,
                Researcher = researcher,
                ResearcherMetadata = researcher.Metadata.Value
            };
        }

        public static Work ToModel(this BookResource resource, Work work)
        {
            var updatedWork = resource.ToModel();

            work.ApplyChanges(updatedWork);

            // Left out when no version was changed
            if (resource.Editions != null)
            {
                work.Versions = updatedWork.Versions;
            }

            return work;
        }

        public static List<BookResource> ToResource(this IEnumerable<Work> models)
        {
            return models?.Select(ToResource).ToList();
        }

        public static List<Work> ToModel(this IEnumerable<BookResource> resources)
        {
            return resources.Select(ToModel).ToList();
        }
    }
}
