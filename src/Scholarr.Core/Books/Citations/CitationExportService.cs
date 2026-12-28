using System.Collections.Generic;
using System.Linq;

namespace Scholarr.Core.Books.Citations
{
    public interface ICitationExportService
    {
        // Every work in the library when no IDs are given
        List<CslItem> Export(List<int> workIds);

        Dictionary<int, CslItem> ExportByWork(List<int> workIds);
    }

    public class CitationExportService : ICitationExportService
    {
        private readonly IWorkService _workService;
        private readonly IWorkAuthorRepository _workAuthorRepository;
        private readonly IResearcherService _researcherService;

        public CitationExportService(IWorkService workService, IWorkAuthorRepository workAuthorRepository, IResearcherService researcherService)
        {
            _workService = workService;
            _workAuthorRepository = workAuthorRepository;
            _researcherService = researcherService;
        }

        public List<CslItem> Export(List<int> workIds)
        {
            return Export(workIds?.Any() == true ? _workService.GetWorks(workIds.Distinct()) : _workService.GetAllWorks())
                        .Values
                        .OrderBy(i => i.Id)
                        .ToList();
        }

        public Dictionary<int, CslItem> ExportByWork(List<int> workIds)
        {
            return Export(_workService.GetWorks(workIds));
        }

        private Dictionary<int, CslItem> Export(List<Work> works)
        {
            var authors = _workAuthorRepository.GetByWorks(works.Select(w => w.Id).ToList()).ToLookup(a => a.WorkId);
            var researchers = _researcherService.GetAllResearchers().ToDictionary(r => r.ResearcherMetadataId, r => r.Name);

            foreach (var work in works)
            {
                work.WorkAuthors = authors[work.Id].ToList();
            }

            return works.ToDictionary(w => w.Id, w => CslMapper.From(w, researchers.GetValueOrDefault(w.ResearcherMetadataId)));
        }
    }
}
