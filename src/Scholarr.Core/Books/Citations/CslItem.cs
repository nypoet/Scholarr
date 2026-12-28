using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Scholarr.Core.Books.Citations
{
    // One entry of a CSL-JSON file, the input of citation tools (#53). The names are the standard's:
    // https://github.com/citation-style-language/schema/blob/master/schemas/input/csl-data.json
    public class CslItem
    {
        // /api/v2 leaves this type alone, since "author" here is the standard's name
        public const string MediaType = "application/vnd.citationstyles.csl+json";

        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("citation-key")]
        public string CitationKey { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("author")]
        public List<CslName> Author { get; set; }

        [JsonPropertyName("issued")]
        public CslDate Issued { get; set; }

        [JsonPropertyName("container-title")]
        public string ContainerTitle { get; set; }

        [JsonPropertyName("publisher")]
        public string Publisher { get; set; }

        [JsonPropertyName("volume")]
        public string Volume { get; set; }

        [JsonPropertyName("issue")]
        public string Issue { get; set; }

        [JsonPropertyName("page")]
        public string Page { get; set; }

        [JsonPropertyName("number")]
        public string Number { get; set; }

        [JsonPropertyName("DOI")]
        public string Doi { get; set; }

        [JsonPropertyName("URL")]
        public string Url { get; set; }

        // Zotero shows it under Extra
        [JsonPropertyName("note")]
        public string Note { get; set; }
    }

    public class CslDate
    {
        [JsonPropertyName("date-parts")]
        public List<List<int>> DateParts { get; set; }
    }
}
