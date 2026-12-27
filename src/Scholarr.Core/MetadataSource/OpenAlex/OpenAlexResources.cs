using System.Collections.Generic;

namespace Scholarr.Core.MetadataSource.OpenAlex
{
    // The parts of OpenAlex's JSON that docs/metadata-mapping.md uses. Property names map from
    // OpenAlex's snake_case (display_name -> DisplayName); fields not listed here are ignored.
    public class AuthorResource
    {
        public string Id { get; set; }
        public string Orcid { get; set; }
        public string DisplayName { get; set; }
        public List<string> DisplayNameAlternatives { get; set; }
        public List<InstitutionResource> LastKnownInstitutions { get; set; }
        public int WorksCount { get; set; }
        public int? CitedByCount { get; set; }
        public SummaryStatsResource SummaryStats { get; set; }
    }

    public class InstitutionResource
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string Ror { get; set; }
    }

    public class SummaryStatsResource
    {
        public int HIndex { get; set; }
        public int I10Index { get; set; }
    }

    public class WorkResource
    {
        public string Id { get; set; }
        public string Doi { get; set; }
        public string Title { get; set; }
        public string PublicationDate { get; set; }
        public int? PublicationYear { get; set; }
        public string Type { get; set; }
        public string Language { get; set; }
        public int CitedByCount { get; set; }
        public bool IsRetracted { get; set; }
        public WorkIdsResource Ids { get; set; }
        public List<AuthorshipResource> Authorships { get; set; }
        public bool IsAuthorsTruncated { get; set; }
        public Dictionary<string, List<int>> AbstractInvertedIndex { get; set; }
        public LocationResource PrimaryLocation { get; set; }
        public LocationResource BestOaLocation { get; set; }
        public List<LocationResource> Locations { get; set; }
        public OpenAccessResource OpenAccess { get; set; }

        // Whether OpenAlex keeps its own cached copy of the full text (#69)
        public HasContentResource HasContent { get; set; }
        public BiblioResource Biblio { get; set; }
        public List<NamedResource> Topics { get; set; }
        public List<NamedResource> Keywords { get; set; }
    }

    public class HasContentResource
    {
        public bool Pdf { get; set; }
    }

    public class WorkIdsResource
    {
        public string Openalex { get; set; }
        public string Doi { get; set; }
        public string Arxiv { get; set; }
    }

    public class AuthorshipResource
    {
        public string AuthorPosition { get; set; }
        public string RawAuthorName { get; set; }
        public AuthorRefResource Author { get; set; }
    }

    public class AuthorRefResource
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string Orcid { get; set; }
    }

    public class LocationResource
    {
        public bool IsOa { get; set; }
        public string LandingPageUrl { get; set; }
        public string PdfUrl { get; set; }
        public string License { get; set; }
        public string Version { get; set; }
        public bool IsAccepted { get; set; }
        public bool IsPublished { get; set; }
        public SourceResource Source { get; set; }
    }

    public class SourceResource
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string IssnL { get; set; }
        public List<string> Issn { get; set; }
        public string Type { get; set; }
        public string HostOrganizationName { get; set; }
    }

    public class OpenAccessResource
    {
        public bool IsOa { get; set; }
        public string OaStatus { get; set; }
        public string OaUrl { get; set; }
    }

    public class BiblioResource
    {
        public string Volume { get; set; }
        public string Issue { get; set; }
        public string FirstPage { get; set; }
        public string LastPage { get; set; }
    }

    public class NamedResource
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
    }

    public class ListResource<T>
    {
        public ListMetaResource Meta { get; set; }
        public List<T> Results { get; set; }
    }

    public class ListMetaResource
    {
        public int Count { get; set; }
        public string NextCursor { get; set; }
    }
}
