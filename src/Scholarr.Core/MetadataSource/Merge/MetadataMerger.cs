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

        public static WorkVersion MainWorkVersion(IEnumerable<WorkVersion> workVersions)
        {
            var list = workVersions?.ToList() ?? new List<WorkVersion>();

            return list.FirstOrDefault(e => e.Monitored) ?? list.FirstOrDefault();
        }

        public static bool HasGaps(Work work, WorkVersion workVersion)
        {
            return work.ReleaseDate == null ||
                   work.WorkType.IsNullOrWhiteSpace() ||
                   (workVersion != null && (workVersion.Overview.IsNullOrWhiteSpace() || workVersion.Publisher.IsNullOrWhiteSpace() || workVersion.PageCount == 0));
        }

        // Returns whether anything was filled in
        public static bool Merge(Work work, WorkVersion workVersion, ProviderRecord record)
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

                if (workVersion != null && workVersion.ReleaseDate == null)
                {
                    workVersion.ReleaseDate = record.ReleaseDate;
                }
            }

            if (work.WorkType.IsNullOrWhiteSpace() && record.WorkType.IsNotNullOrWhiteSpace())
            {
                work.WorkType = record.WorkType;
                Fill("workType");
            }

            if (workVersion == null)
            {
                return filled;
            }

            var arxivPreprint = record.Provider == Arxiv && work.WorkType == Preprint;

            if (record.Overview.IsNotNullOrWhiteSpace() &&
                (workVersion.Overview.IsNullOrWhiteSpace() || (arxivPreprint && workVersion.Overview != record.Overview)))
            {
                workVersion.Overview = record.Overview;
                Fill("overview");
            }

            if (workVersion.Publisher.IsNullOrWhiteSpace() && record.Publisher.IsNotNullOrWhiteSpace())
            {
                workVersion.Publisher = record.Publisher;
                Fill("publisher");
            }

            if (workVersion.PageCount == 0 && record.PageCount > 0)
            {
                workVersion.PageCount = record.PageCount;
                Fill("pageCount");
            }

            if (workVersion.Disambiguation.IsNullOrWhiteSpace() && record.Comment.IsNotNullOrWhiteSpace())
            {
                workVersion.Disambiguation = record.Comment;
                Fill("comment");
            }

            return filled;
        }
    }
}
