using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.MetadataSource.Arxiv;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MetadataSource.OpenAlex
{
    // Turns OpenAlex records into Scholarr's model as docs/metadata-mapping.md describes.
    // No network access. Until Phase 2 the model keeps Readarr's names: a researcher is an
    // Author, a work is a Book, and each work has one Edition until version columns exist.
    public static class OpenAlexMapper
    {
        public const string UntitledWork = "Untitled work";

        public static Author MapAuthor(AuthorResource resource, IEnumerable<WorkResource> works)
        {
            var metadata = MapAuthorMetadata(resource);
            var books = (works ?? Enumerable.Empty<WorkResource>()).Where(w => w?.Id != null).Select(MapBook).ToList();

            books.ForEach(b => b.AuthorMetadata = metadata);

            return new Author
            {
                Metadata = metadata,
                CleanName = metadata.Name.CleanAuthorName(),
                Books = books,
                Series = new List<Series>()
            };
        }

        public static AuthorMetadata MapAuthorMetadata(AuthorResource resource)
        {
            var id = OpenAlexProxy.ShortId(resource.Id);
            var name = (resource.DisplayName ?? id).CleanSpaces();

            var metadata = new AuthorMetadata
            {
                ForeignAuthorId = id,
                TitleSlug = id,
                Name = name,
                SortName = name.ToLower(),
                NameLastFirst = name.ToLastFirst(),
                Status = AuthorStatusType.Continuing,
                Ratings = new Ratings(),

                // Shown next to the name so people with the same name can be told apart
                Disambiguation = resource.LastKnownInstitutions?.FirstOrDefault()?.DisplayName,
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

        public static Book MapBook(WorkResource resource)
        {
            var id = OpenAlexProxy.ShortId(resource.Id);
            var title = resource.Title.IsNotNullOrWhiteSpace() ? resource.Title.CleanSpaces() : UntitledWork;
            var released = ParseDate(resource.PublicationDate, resource.PublicationYear);

            var book = new Book
            {
                ForeignBookId = id,
                ForeignEditionId = id,
                TitleSlug = id,
                Title = title,
                CleanTitle = Parser.Parser.CleanAuthorName(title),
                ReleaseDate = released,
                WorkType = resource.Type,
                Doi = BareDoi(resource.Doi ?? resource.Ids?.Doi),
                ArxivId = ArxivId(resource),
                VenueId = OpenAlexProxy.ShortId(resource.PrimaryLocation?.Source?.Id),
                VenueName = resource.PrimaryLocation?.Source?.DisplayName,
                CitationCount = resource.CitedByCount,
                IsRetracted = resource.IsRetracted,
                OpenAccessStatus = resource.OpenAccess?.OaStatus,
                Genres = (resource.Topics ?? new List<NamedResource>()).Select(t => t.DisplayName).Where(t => t != null).Distinct().ToList(),
                Links = new List<Links>(),
                RelatedBooks = new List<int>()
            };

            if (resource.Doi.IsNotNullOrWhiteSpace())
            {
                book.Links.Add(new Links { Url = resource.Doi, Name = "DOI" });
            }

            book.Links.Add(new Links { Url = resource.Id, Name = "OpenAlex" });

            // The DOI and arXiv links stay until the work page builds them from the columns (#43)
            if (book.ArxivId != null)
            {
                book.Links.Add(new Links { Url = "https://arxiv.org/abs/" + book.ArxivId, Name = ArxivMapper.Host });
            }

            var location = resource.PrimaryLocation;

            var edition = new Edition
            {
                ForeignEditionId = id,
                TitleSlug = id,
                Title = title,
                Language = Language(resource.Language),
                Overview = RebuildAbstract(resource.AbstractInvertedIndex) ?? string.Empty,
                Publisher = location?.Source?.DisplayName ?? location?.Source?.HostOrganizationName,
                PageCount = PageCount(resource.Biblio),
                ReleaseDate = released,
                IsEbook = true,
                Ratings = new Ratings(),
                Monitored = true
            };

            if (location?.LandingPageUrl != null)
            {
                edition.Links.Add(new Links { Url = location.LandingPageUrl, Name = location.Source?.DisplayName ?? "Landing page" });
            }

            book.Editions = new List<Edition> { edition };

            return book;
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
