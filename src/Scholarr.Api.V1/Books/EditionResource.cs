using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Scholarr.Core.Books;
using Scholarr.Core.MediaCover;
using Scholarr.Http.REST;
using Swashbuckle.AspNetCore.Annotations;

namespace Scholarr.Api.V1.Books
{
    public class EditionResource : RestResource
    {
        public int BookId { get; set; }
        public string ForeignEditionId { get; set; }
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
        public List<MediaCover> Images { get; set; }
        public List<Links> Links { get; set; }
        public Ratings Ratings { get; set; }
        public VersionType VersionType { get; set; }
        public int? ArxivVersion { get; set; }
        public string PdfUrl { get; set; }
        public string License { get; set; }
        public bool IsOpenAccess { get; set; }
        public bool Monitored { get; set; }
        public bool ManualAdd { get; set; }
        public string RemoteCover { get; set; }

        //Hiding this so people don't think its usable (only used to set the initial state)
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        [SwaggerIgnore]
        public bool Grabbed { get; set; }
    }

    public static class EditionResourceMapper
    {
        public static EditionResource ToResource(this WorkVersion model)
        {
            if (model == null)
            {
                return null;
            }

            return new EditionResource
            {
                Id = model.Id,
                BookId = model.WorkId,
                ForeignEditionId = model.ForeignVersionId,
                TitleSlug = model.TitleSlug,
                Isbn13 = model.Isbn13,
                Asin = model.Asin,
                Title = model.Title,
                Language = model.Language,
                Overview = model.Overview,
                Format = model.Format,
                IsEbook = model.IsEbook,
                Disambiguation = model.Disambiguation,
                Publisher = model.Publisher,
                PageCount = model.PageCount,
                ReleaseDate = model.ReleaseDate,
                Images = model.Images,
                Links = model.Links,
                Ratings = model.Ratings,
                VersionType = model.VersionType,
                ArxivVersion = model.ArxivVersion,
                PdfUrl = model.PdfUrl,
                License = model.License,
                IsOpenAccess = model.IsOpenAccess,
                Monitored = model.Monitored,
                ManualAdd = model.ManualAdd
            };
        }

        public static WorkVersion ToModel(this EditionResource resource)
        {
            if (resource == null)
            {
                return null;
            }

            return new WorkVersion
            {
                Id = resource.Id,
                WorkId = resource.BookId,
                ForeignVersionId = resource.ForeignEditionId,
                TitleSlug = resource.TitleSlug,
                Isbn13 = resource.Isbn13,
                Asin = resource.Asin,
                Title = resource.Title,
                Language = resource.Language,
                Overview = resource.Overview,
                Format = resource.Format,
                IsEbook = resource.IsEbook,
                Disambiguation = resource.Disambiguation,
                Publisher = resource.Publisher,
                PageCount = resource.PageCount,
                ReleaseDate = resource.ReleaseDate,
                Images = resource.Images,
                Links = resource.Links,
                Ratings = resource.Ratings,
                VersionType = resource.VersionType,
                ArxivVersion = resource.ArxivVersion,
                PdfUrl = resource.PdfUrl,
                License = resource.License,
                IsOpenAccess = resource.IsOpenAccess,
                Monitored = resource.Monitored,
                ManualAdd = resource.ManualAdd
            };
        }

        public static List<EditionResource> ToResource(this IEnumerable<WorkVersion> models)
        {
            return models?.Select(ToResource).ToList();
        }

        public static List<WorkVersion> ToModel(this IEnumerable<EditionResource> resources)
        {
            return resources.Select(ToModel).ToList();
        }
    }
}
