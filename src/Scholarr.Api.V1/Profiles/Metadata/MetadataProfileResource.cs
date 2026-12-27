using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Profiles.Metadata
{
    public class MetadataProfileResource : RestResource
    {
        public string Name { get; set; }
        public double MinPopularity { get; set; }
        public bool SkipMissingDate { get; set; }
        public int? MinYear { get; set; }
        public int? MaxYear { get; set; }
        public int MinCitations { get; set; }
        public int CitationGraceYears { get; set; }
        public string AllowedLanguages { get; set; }
        public int MinPages { get; set; }
        public List<string> Ignored { get; set; }
        public List<string> SkipWorkTypes { get; set; }
    }

    public static class MetadataProfileResourceMapper
    {
        public static MetadataProfileResource ToResource(this MetadataProfile model)
        {
            if (model == null)
            {
                return null;
            }

            return new MetadataProfileResource
            {
                Id = model.Id,
                Name = model.Name,
                MinPopularity = model.MinPopularity,
                SkipMissingDate = model.SkipMissingDate,
                MinYear = model.MinYear,
                MaxYear = model.MaxYear,
                MinCitations = model.MinCitations,
                CitationGraceYears = model.CitationGraceYears,
                AllowedLanguages = model.AllowedLanguages,
                MinPages = model.MinPages,
                Ignored = model.Ignored,
                SkipWorkTypes = model.SkipWorkTypes
            };
        }

        public static MetadataProfile ToModel(this MetadataProfileResource resource)
        {
            if (resource == null)
            {
                return null;
            }

            return new MetadataProfile
            {
                Id = resource.Id,
                Name = resource.Name,
                MinPopularity = resource.MinPopularity,
                SkipMissingDate = resource.SkipMissingDate,
                MinYear = resource.MinYear,
                MaxYear = resource.MaxYear,
                MinCitations = resource.MinCitations,
                CitationGraceYears = resource.CitationGraceYears,
                AllowedLanguages = resource.AllowedLanguages,
                MinPages = resource.MinPages,
                Ignored = resource.Ignored,
                SkipWorkTypes = resource.SkipWorkTypes ?? new List<string>()
            };
        }

        public static List<MetadataProfileResource> ToResource(this IEnumerable<MetadataProfile> models)
        {
            return models.Select(ToResource).ToList();
        }
    }
}
