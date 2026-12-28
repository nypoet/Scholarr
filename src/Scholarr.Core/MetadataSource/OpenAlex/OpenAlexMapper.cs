using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.Arxiv;
using Scholarr.Core.MetadataSource.Pmc;
using Scholarr.Core.Parser;

namespace Scholarr.Core.MetadataSource.OpenAlex
{
    // Turns OpenAlex records into Scholarr's model as docs/metadata-mapping.md describes.
    // No network access. Each copy of a work (OpenAlex location) is a WorkVersion, shown as a Version.
    public static class OpenAlexMapper
    {
        public const string UntitledWork = "Untitled work";

        public static Researcher MapResearcher(AuthorResource resource, IEnumerable<WorkResource> records)
        {
            var metadata = MapResearcherMetadata(resource);
            var works = (records ?? Enumerable.Empty<WorkResource>()).Where(w => w?.Id != null).Select(MapWork).ToList();

            works.ForEach(b => b.ResearcherMetadata = metadata);

            return new Researcher
            {
                Metadata = metadata,
                CleanName = metadata.Name.CleanResearcherName(),
                Works = works,
                Collections = new List<Collection>()
            };
        }

        public static ResearcherMetadata MapResearcherMetadata(AuthorResource resource)
        {
            var id = OpenAlexProxy.ShortId(resource.Id);
            var name = (resource.DisplayName ?? id).CleanSpaces();

            var metadata = new ResearcherMetadata
            {
                ForeignResearcherId = id,
                TitleSlug = id,
                Name = name,
                SortName = name.ToLower(),
                NameLastFirst = name.ToLastFirst(),
                Status = ResearcherStatusType.Continuing,
                Ratings = new Ratings(),

                // Shown next to the name so people with the same name can be told apart
                Disambiguation = resource.LastKnownInstitutions?.FirstOrDefault()?.DisplayName,
                CitationCount = resource.CitedByCount,
                HIndex = resource.SummaryStats?.HIndex,
                I10Index = resource.SummaryStats?.I10Index,
                Aliases = (resource.DisplayNameAlternatives ?? new List<string>())
                    .Select(a => a.CleanSpaces())
                    .Where(a => a.IsNotNullOrWhiteSpace() && a != name)
                    .Distinct()
                    .ToList()
            };

            metadata.SortNameLastFirst = metadata.NameLastFirst.ToLower();
            metadata.Links.Add(new Links { Url = resource.Id, Name = "OpenAlex" });

            var orcid = BareOrcid(resource.Orcid);

            if (orcid != null)
            {
                metadata.Links.Add(new Links { Url = "https://orcid.org/" + orcid, Name = "ORCID" });
            }

            return metadata;
        }

        public static Work MapWork(WorkResource resource)
        {
            var id = OpenAlexProxy.ShortId(resource.Id);
            var title = resource.Title.IsNotNullOrWhiteSpace() ? resource.Title.CleanSpaces() : UntitledWork;
            var released = ParseDate(resource.PublicationDate, resource.PublicationYear);

            var work = new Work
            {
                ForeignWorkId = id,
                AnyVersionOk = true, // Best available Version, until a copy is pinned (#64)
                TitleSlug = id,
                Title = title,
                CleanTitle = Parser.Parser.CleanResearcherName(title),
                ReleaseDate = released,
                WorkType = resource.Type,
                Doi = BareDoi(resource.Doi ?? resource.Ids?.Doi),
                ArxivId = ArxivId(resource),
                Volume = OrNull(resource.Biblio?.Volume),
                Issue = OrNull(resource.Biblio?.Issue),
                Pages = Pages(resource.Biblio),
                VenueId = OpenAlexProxy.ShortId(resource.PrimaryLocation?.Source?.Id),
                VenueName = resource.PrimaryLocation?.Source?.DisplayName,
                CitationCount = resource.CitedByCount,
                IsRetracted = resource.IsRetracted,
                OpenAccessStatus = resource.OpenAccess?.OaStatus,
                WorkAuthors = MapWorkAuthors(resource),
                WorkAuthorsTruncated = resource.IsAuthorsTruncated,
                Genres = (resource.Topics ?? new List<NamedResource>()).Select(t => t.DisplayName).Where(t => t != null).Distinct().ToList(),
                Links = new List<Links>(),
                RelatedWorks = new List<int>()
            };

            // The DOI and arXiv ID are fields of their own; the work page links them
            work.Links.Add(new Links { Url = resource.Id, Name = "OpenAlex" });

            work.Versions = MapVersions(resource, id, title, released, work.ArxivId);
            work.ForeignVersionId = work.Versions.Value.First().ForeignVersionId;

            return work;
        }

        // Every author in the paper's order (#87). One OpenAlex could not identify has a name but no ID
        public static List<WorkAuthor> MapWorkAuthors(WorkResource resource)
        {
            return (resource.Authorships ?? new List<AuthorshipResource>())
                .Select(a => (a.Author, Name: (a.Author?.DisplayName ?? a.RawAuthorName)?.CleanSpaces()))
                .Where(a => a.Name.IsNotNullOrWhiteSpace())
                .Select((a, index) => new WorkAuthor
                {
                    Position = index + 1,
                    Name = a.Name,
                    ForeignResearcherId = OpenAlexProxy.ShortId(a.Author?.Id),
                    Orcid = BareOrcid(a.Author?.Orcid)
                })
                .ToList();
        }

        // One Version per copy (#62), the primary copy first and monitored; it holds the abstract
        // and page count. Closed copies are kept and marked: they show where a work is published.
        public static List<WorkVersion> MapVersions(WorkResource resource, string workId, string title, DateTime? released, string arxivId)
        {
            var locations = (resource.Locations ?? new List<LocationResource>()).Where(l => l != null).ToList();
            var primary = resource.PrimaryLocation;

            if (primary != null && !locations.Any(l => SameCopy(l, primary)))
            {
                locations.Insert(0, primary);
            }

            locations = locations.OrderByDescending(l => primary != null && SameCopy(l, primary)).ToList();

            var sharedSources = locations.GroupBy(l => l.Source?.Id).Where(g => g.Key != null && g.Count() > 1).Select(g => g.Key).ToHashSet();

            var versions = locations
                .Select(l => (Location: l, Key: VersionKey(workId, l, arxivId, sharedSources)))
                .Where(x => x.Key != null)
                .DistinctBy(x => x.Key)
                .Select(x => MapVersion(x.Location, x.Key, title, released))
                .ToList();

            if (arxivId != null && !versions.Any(v => v.ForeignVersionId == ArxivKey(workId, arxivId)))
            {
                var arxiv = MapVersion(new LocationResource { IsOa = true, Version = "submittedVersion", LandingPageUrl = "https://arxiv.org/abs/" + arxivId }, ArxivKey(workId, arxivId), title, released);
                arxiv.Publisher = "arXiv";
                arxiv.PdfUrl = "https://arxiv.org/pdf/" + arxivId;
                versions.Add(arxiv);
            }

            if (!versions.Any())
            {
                // Nothing to tell copies apart: one Version keyed by the work, as before #62
                versions.Add(MapVersion(new LocationResource(), workId, title, released));
            }

            var main = versions.First();
            main.Monitored = true;
            main.Language = Language(resource.Language);
            main.Overview = RebuildAbstract(resource.AbstractInvertedIndex) ?? string.Empty;
            main.PageCount = PageCount(resource.Biblio);

            return versions;
        }

        // "W1:arxiv:2511.02864" for the arXiv copy, whichever provider lists it; "W1:S123" for a copy
        // in a source; the landing page when OpenAlex names no source or the source has two copies.
        // Keys are unique across the database, so they start with the work ID.
        public static string VersionKey(string workId, LocationResource location, string arxivId, ISet<string> sharedSources = null)
        {
            if (arxivId != null && IsArxiv(location))
            {
                return ArxivKey(workId, arxivId);
            }

            var source = OpenAlexProxy.ShortId(location.Source?.Id);
            var url = location.LandingPageUrl ?? location.PdfUrl;

            if (source != null && (sharedSources == null || !sharedSources.Contains(location.Source.Id) || url == null))
            {
                return $"{workId}:{source}";
            }

            return url == null ? null : source == null ? $"{workId}:{url}" : $"{workId}:{source}:{url}";
        }

        public static string ArxivKey(string workId, string arxivId)
        {
            return $"{workId}:arxiv:{arxivId}";
        }

        public static VersionType MapVersionType(LocationResource location)
        {
            return location.Version switch
            {
                "submittedVersion" => VersionType.Preprint,
                "acceptedVersion" => VersionType.Accepted,
                "publishedVersion" => VersionType.Published,
                _ => location.IsPublished ? VersionType.Published : location.IsAccepted ? VersionType.Accepted : IsArxiv(location) ? VersionType.Preprint : VersionType.Unknown
            };
        }

        // OpenAlex often lists an open PMC copy with no PDF link. Direct fetches PMC links from NIH's
        // cloud service (#75), so the copy gets a link and the Open Access indexer offers it.
        private static string PmcPdfUrl(LocationResource location)
        {
            var pmcId = location.IsOa ? PmcCloud.PmcId(location.LandingPageUrl) : null;

            return pmcId == null ? null : $"https://pmc.ncbi.nlm.nih.gov/articles/{pmcId}/pdf/";
        }

        // Likewise an open MDPI copy may have only its DOI; Direct fetches it from MDPI's file server (#77)
        private static string MdpiDoiUrl(LocationResource location)
        {
            var url = location.LandingPageUrl?.Trim();

            return location.IsOa && url != null && Regex.IsMatch(url, @"^https?://(?:dx\.)?doi\.org/10\.3390/[a-z]+\d+$", RegexOptions.IgnoreCase) ? url : null;
        }

        private static WorkVersion MapVersion(LocationResource location, string key, string title, DateTime? released)
        {
            var version = new WorkVersion
            {
                ForeignVersionId = key,
                TitleSlug = key,
                Title = title,
                Publisher = IsArxiv(location) ? "arXiv" : location.Source?.DisplayName ?? location.Source?.HostOrganizationName,
                ReleaseDate = released,
                IsEbook = true,
                Ratings = new Ratings(),
                VersionType = MapVersionType(location),
                PdfUrl = location.PdfUrl ?? PmcPdfUrl(location) ?? MdpiDoiUrl(location),
                License = location.License,
                IsOpenAccess = location.IsOa
            };

            if (location.LandingPageUrl != null)
            {
                version.Links.Add(new Links { Url = location.LandingPageUrl, Name = version.Publisher ?? "Landing page" });
            }

            return version;
        }

        private static bool IsArxiv(LocationResource location)
        {
            return new[] { location.LandingPageUrl, location.PdfUrl }.Any(u => u != null && ArxivProxy.ParseId(u.Trim().Replace(".pdf", string.Empty)).Id != null) ||
                   string.Equals(location.Source?.DisplayName, "arXiv", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(location.Source?.DisplayName, "arXiv (Cornell University)", StringComparison.OrdinalIgnoreCase);
        }

        private static bool SameCopy(LocationResource a, LocationResource b)
        {
            return ReferenceEquals(a, b) ||
                   (a.LandingPageUrl == b.LandingPageUrl && a.PdfUrl == b.PdfUrl && a.Source?.Id == b.Source?.Id);
        }

        // OpenAlex sends abstracts as word -> positions; put the words back in order
        public static string RebuildAbstract(Dictionary<string, List<int>> invertedIndex)
        {
            if (invertedIndex == null || invertedIndex.Count == 0)
            {
                return null;
            }

            var words = invertedIndex
                .SelectMany(w => w.Value.Select(position => (position, word: w.Key)))
                .OrderBy(w => w.position)
                .Select(w => w.word);

            return string.Join(" ", words);
        }

        // The work's arXiv ID without version: from ids.arxiv, otherwise from an arxiv.org copy
        public static string ArxivId(WorkResource resource)
        {
            var candidates = new[] { resource.Ids?.Arxiv }
                .Concat((resource.Locations ?? new List<LocationResource>()).SelectMany(l => new[] { l.LandingPageUrl, l.PdfUrl }))
                .Where(u => u.IsNotNullOrWhiteSpace());

            return candidates
                .Select(u => ArxivProxy.ParseId(u.Trim().Replace(".pdf", string.Empty)).Id)
                .FirstOrDefault(id => id != null);
        }

        // "https://doi.org/10.1109/TIT.2005.862083" -> "10.1109/tit.2005.862083", or null
        public static string BareDoi(string doi)
        {
            var bare = OpenAlexProxy.BareDoi(doi);

            return bare.IsNullOrWhiteSpace() ? null : bare;
        }

        // "https://orcid.org/0000-0002-0140-7641" -> "0000-0002-0140-7641"
        public static string BareOrcid(string orcid)
        {
            if (orcid.IsNullOrWhiteSpace())
            {
                return null;
            }

            return orcid.Trim().Replace("https://orcid.org/", string.Empty).Replace("http://orcid.org/", string.Empty).ToUpperInvariant();
        }

        private static DateTime? ParseDate(string date, int? year)
        {
            if (DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
            {
                return parsed;
            }

            return year.HasValue && year > 0 ? new DateTime(year.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc) : null;
        }

        // Stored as the three-letter code the metadata profile's language filter uses ("en" -> "eng")
        private static string Language(string code)
        {
            return code.IsNullOrWhiteSpace() ? null : IsoLanguages.Find(code)?.ThreeLetterCode ?? code;
        }

        private static string OrNull(string value)
        {
            return value.IsNullOrWhiteSpace() ? null : value.Trim();
        }

        // "1735-1780", or the first page alone, which may be an article number
        private static string Pages(BiblioResource biblio)
        {
            var first = OrNull(biblio?.FirstPage);
            var last = OrNull(biblio?.LastPage);

            return first == null || last == null || first == last ? first ?? last : $"{first}-{last}";
        }

        private static int PageCount(BiblioResource biblio)
        {
            if (int.TryParse(biblio?.FirstPage, out var first) && int.TryParse(biblio?.LastPage, out var last) && last >= first)
            {
                return last - first + 1;
            }

            return 0;
        }
    }
}
