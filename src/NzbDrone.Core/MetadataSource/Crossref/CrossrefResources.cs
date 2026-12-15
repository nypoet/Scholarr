using System.Collections.Generic;
using Newtonsoft.Json;

namespace NzbDrone.Core.MetadataSource.Crossref
{
    // The parts of a Crossref work (https://api.crossref.org/swagger-ui) that docs/metadata-mapping.md
    // uses. Property names are matched in kebab case ("container-title").
    public class CrossrefResponse<T>
    {
        public string Status { get; set; }
        public T Message { get; set; }
    }

    public class CrossrefWorkResource
    {
        public string Doi { get; set; }
        public string Url { get; set; }
        public List<string> Title { get; set; }
        public string Type { get; set; }
        public CrossrefDateResource Issued { get; set; }
        public CrossrefDateResource Published { get; set; }
        public string Abstract { get; set; }
        public string Publisher { get; set; }
        public string Page { get; set; }
        public string Volume { get; set; }
        public string Issue { get; set; }
        public List<string> ContainerTitle { get; set; }
        public int? IsReferencedByCount { get; set; }

        // Full-text links (#78); "URL" in Crossref's JSON
        public List<CrossrefLinkResource> Link { get; set; }
    }

    public class CrossrefLinkResource
    {
        [JsonProperty("URL")]
        public string Url { get; set; }
        public string ContentType { get; set; }

        // "vor" (published), "am" (accepted manuscript) or "unspecified"
        public string ContentVersion { get; set; }

        // "text-mining", "similarity-checking", "syndication" or "unspecified"
        public string IntendedApplication { get; set; }
    }

    public class CrossrefDateResource
    {
        // [[year, month, day]]; month and day may be missing
        public List<List<int?>> DateParts { get; set; }
    }
}
