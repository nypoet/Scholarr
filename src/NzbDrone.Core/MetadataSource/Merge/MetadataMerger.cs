using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.MetadataSource.Arxiv;
using NzbDrone.Core.MetadataSource.OpenAlex;

namespace NzbDrone.Core.MetadataSource.Merge
{
    // The precedence rule (docs/metadata-mapping.md): OpenAlex's value wins; a later provider only
    // fills a field OpenAlex left empty, and the work records which provider filled it. The one
    // exception: arXiv's abstract wins for preprints, since arXiv is where they are written. The
    // title always stays OpenAlex's. Field names are recorded in camelCase, as the database stores keys.
    public static class MetadataMerger
    {
        public const string Crossref = "Crossref";
        public const string Arxiv = "arXiv";
        public const string Preprint = "preprint";

        public static string Doi(Book book)
        {
            var doi = OpenAlexProxy.BareDoi(book.Links?.FirstOrDefault(l => l.Name == "DOI")?.Url);

            return doi.IsNullOrWhiteSpace() ? null : doi;
        }

        public static string ArxivId(Book book)
        {
            var link = book.Links?.FirstOrDefault(l => l.Name == Arxiv)?.Url;

            return link == null ? null : ArxivProxy.ParseId(link).Id;
        }

        public static Edition MainEdition(IEnumerable<Edition> editions)
        {
            var list = editions?.ToList() ?? new List<Edition>();

            return list.FirstOrDefault(e => e.Monitored) ?? list.FirstOrDefault();
        }

        public static bool HasGaps(Book book, Edition edition)
        {
            return book.ReleaseDate == null ||
                   book.WorkType.IsNullOrWhiteSpace() ||
                   (edition != null && (edition.Overview.IsNullOrWhiteSpace() || edition.Publisher.IsNullOrWhiteSpace() || edition.PageCount == 0));
        }

        // Returns whether anything was filled in
        public static bool Merge(Book book, Edition edition, ProviderRecord record)
        {
            if (record is not { Found: true })
            {
                return false;
            }

            var filled = false;

            void Fill(string field)
            {
                book.MetadataSources ??= new Dictionary<string, string>();
                book.MetadataSources[field] = record.Provider;
                filled = true;
            }

            if (book.ReleaseDate == null && record.ReleaseDate != null)
            {
                book.ReleaseDate = record.ReleaseDate;
                Fill("releaseDate");

                if (edition != null && edition.ReleaseDate == null)
                {
                    edition.ReleaseDate = record.ReleaseDate;
                }
            }

            if (book.WorkType.IsNullOrWhiteSpace() && record.WorkType.IsNotNullOrWhiteSpace())
            {
                book.WorkType = record.WorkType;
                Fill("workType");
            }

            if (edition == null)
            {
                return filled;
            }

            var arxivPreprint = record.Provider == Arxiv && book.WorkType == Preprint;

            if (record.Overview.IsNotNullOrWhiteSpace() &&
                (edition.Overview.IsNullOrWhiteSpace() || (arxivPreprint && edition.Overview != record.Overview)))
            {
                edition.Overview = record.Overview;
                Fill("overview");
            }

            if (edition.Publisher.IsNullOrWhiteSpace() && record.Publisher.IsNotNullOrWhiteSpace())
            {
                edition.Publisher = record.Publisher;
                Fill("publisher");
            }

            if (edition.PageCount == 0 && record.PageCount > 0)
            {
                edition.PageCount = record.PageCount;
                Fill("pageCount");
            }

            if (edition.Disambiguation.IsNullOrWhiteSpace() && record.Comment.IsNotNullOrWhiteSpace())
            {
                edition.Disambiguation = record.Comment;
                Fill("comment");
            }

            return filled;
        }
    }
}
