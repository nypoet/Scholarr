using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource.Merge
{
    public interface IMetadataMergeService
    {
        // Applies saved answers from other providers to works just fetched from OpenAlex, without
        // asking them again, so filled-in values survive every refresh. Crossref answers are keyed
        // by DOI (nothing asks Crossref automatically: OpenAlex already carries its data); arXiv
        // answers by arXiv ID, saved by ArxivFillInService.
        void ApplySaved(IEnumerable<Work> works);
    }

    public class MetadataMergeService : IMetadataMergeService
    {
        private readonly IProviderRecordRepository _repository;

        public MetadataMergeService(IProviderRecordRepository repository)
        {
            _repository = repository;
        }

        // Crossref first, then arXiv: each fills what is still empty
        public void ApplySaved(IEnumerable<Work> works)
        {
            var list = works.ToList();

            Apply(list, MetadataMerger.Crossref, MetadataMerger.Doi);
            Apply(list, MetadataMerger.Arxiv, MetadataMerger.ArxivId);
        }

        private void Apply(List<Work> works, string provider, Func<Work, string> identifier)
        {
            var keyed = works.Select(b => (Work: b, Id: identifier(b))).Where(x => x.Id != null).ToList();

            if (!keyed.Any())
            {
                return;
            }

            var records = _repository.Find(provider, keyed.Select(x => x.Id))
                .Where(r => r.Found)
                .ToDictionary(r => r.Identifier);

            foreach (var (work, id) in keyed)
            {
                if (records.TryGetValue(id, out var record))
                {
                    MetadataMerger.Merge(work, MetadataMerger.MainWorkVersion(work.Editions?.Value), record);
                }
            }
        }
    }
}
