using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource.Merge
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

        public static string Doi(Work work)
        {
            return work.Doi.IsNullOrWhiteSpace() ? null : work.Doi;
        }

        public static string ArxivId(Work work)
        {
            return work.ArxivId.IsNullOrWhiteSpace() ? null : work.ArxivId;
        }

        public static Edition MainEdition(IEnumerable<Edition> editions)
        {
            var list = editions?.ToList() ?? new List<Edition>();

            return list.FirstOrDefault(e => e.Monitored) ?? list.FirstOrDefault();
        }

        public static bool HasGaps(Work work, Edition edition)
        {
            return work.ReleaseDate == null ||
                   work.WorkType.IsNullOrWhiteSpace() ||
                   (edition != null && (edition.Overview.IsNullOrWhiteSpace() || edition.Publisher.IsNullOrWhiteSpace() || edition.PageCount == 0));
        }

        // Returns whether anything was filled in
        public static bool Merge(Work work, Edition edition, ProviderRecord record)
        {
            if (record is not { Found: true })
            {
                return false;
            }

            var filled = false;

            void Fill(string field)
            {
                work.MetadataSources ??= new Dictionary<string, string>();
                work.MetadataSources[field] = record.Provider;
                filled = true;
            }

            if (work.ReleaseDate == null && record.ReleaseDate != null)
            {
                work.ReleaseDate = record.ReleaseDate;
                Fill("releaseDate");

                if (edition != null && edition.ReleaseDate == null)
                {
                    edition.ReleaseDate = record.ReleaseDate;
                }
            }

            if (work.WorkType.IsNullOrWhiteSpace() && record.WorkType.IsNotNullOrWhiteSpace())
            {
                work.WorkType = record.WorkType;
                Fill("workType");
            }

            if (edition == null)
            {
                return filled;
            }

            var arxivPreprint = record.Provider == Arxiv && work.WorkType == Preprint;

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
