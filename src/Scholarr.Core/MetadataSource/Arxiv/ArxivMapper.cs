using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.OpenAlex;

namespace Scholarr.Core.MetadataSource.Arxiv
{
    // Maps an arXiv entry into the library model (docs/metadata-mapping.md). The work is keyed by the
    // arXiv ID without its version; the version (v2) belongs to the WorkVersion. arXiv entries are
    // always preprints and their date is the first submission.
    public static class ArxivMapper
    {
        public const string Host = "arXiv";

        public static Work MapWork(ArxivEntry entry)
        {
            var title = entry.Title ?? OpenAlexMapper.UntitledWork;
            var versionId = entry.Version > 0 ? $"{entry.Id}v{entry.Version}" : entry.Id;

            var work = new Work
            {
                ForeignBookId = entry.Id,
                AnyEditionOk = true, // Best available Version, until a copy is pinned (#64)
                ForeignEditionId = versionId,
                TitleSlug = entry.Id,
                Title = title,
                CleanTitle = Parser.Parser.CleanResearcherName(title),
                ReleaseDate = entry.Published,
                WorkType = "preprint",
                ArxivId = entry.Id,
                Genres = entry.Categories.ToList(),
                Links = new List<Links> { new Links { Url = "https://arxiv.org/abs/" + entry.Id, Name = Host } },
                RelatedBooks = new List<int>()
            };

            var edition = new WorkVersion
            {
                ForeignEditionId = versionId,
                TitleSlug = versionId,
                Title = title,
                Overview = entry.Summary ?? string.Empty,
                Publisher = Host,
                Disambiguation = entry.Comment,
                ReleaseDate = entry.Updated ?? entry.Published,
                IsEbook = true,
                Ratings = new Ratings(),
                Monitored = true
            };

            if (entry.AbstractUrl.IsNotNullOrWhiteSpace())
            {
                edition.Links.Add(new Links { Url = entry.AbstractUrl, Name = Host });
            }

            work.Editions = new List<WorkVersion> { edition };

            return work;
        }
    }
}
