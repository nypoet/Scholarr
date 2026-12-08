using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Books;

namespace NzbDrone.Core.MetadataSource.Merge
{
    public interface IMetadataMergeService
    {
        // Applies saved answers from other providers to works just fetched from OpenAlex, without
        // asking them again, so filled-in values survive every refresh. Crossref answers are keyed
        // by DOI; nothing asks Crossref automatically, because OpenAlex already carries Crossref's
        // data (#35). arXiv answers are added by #36.
        void ApplySaved(IEnumerable<Book> books);
    }

    public class MetadataMergeService : IMetadataMergeService
    {
        private readonly IProviderRecordRepository _repository;

        public MetadataMergeService(IProviderRecordRepository repository)
        {
            _repository = repository;
        }

        public void ApplySaved(IEnumerable<Book> books)
        {
            var withDoi = books.Select(b => (Book: b, Doi: MetadataMerger.Doi(b))).Where(x => x.Doi != null).ToList();

            if (!withDoi.Any())
            {
                return;
            }

            var records = _repository.Find(MetadataMerger.Crossref, withDoi.Select(x => x.Doi))
                .Where(r => r.Found)
                .ToDictionary(r => r.Identifier);

            foreach (var (book, doi) in withDoi)
            {
                if (records.TryGetValue(doi, out var record))
                {
                    MetadataMerger.Merge(book, MetadataMerger.MainEdition(book.Editions?.Value), record);
                }
            }
        }
    }
}
