using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.ImportLists.OpenAlex
{
    public interface IListPapers
    {
        // The papers to add; without those the library has or excludes
        List<ImportListItemInfo> NotInLibrary(IEnumerable<WorkResource> works, ProviderDefinition list, int listWorks);
    }

    public class ListPapers : IListPapers
    {
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IImportListExclusionService _exclusionService;
        private readonly IMergedWorks _mergedWorks;

        public ListPapers(IResearcherService researcherService, IWorkService workService, IImportListExclusionService exclusionService, IMergedWorks mergedWorks)
        {
            _researcherService = researcherService;
            _workService = workService;
            _exclusionService = exclusionService;
            _mergedWorks = mergedWorks;
        }

        public List<ImportListItemInfo> NotInLibrary(IEnumerable<WorkResource> works, ProviderDefinition list, int listWorks)
        {
            var researchers = _researcherService.GetAllResearchers().Select(a => a.ForeignResearcherId).ToHashSet();
            var items = works.Select(w => ToItem(w, researchers, list, listWorks)).Where(i => i != null).ToList();
            var ids = items.Select(i => i.WorkForeignId).ToList();

            // No researcher has ID 0, so this finds the works by their IDs only
            var known = _workService.GetWorksForRefresh(0, ids).Select(b => b.ForeignWorkId).ToHashSet();
            known.UnionWith(_exclusionService.FindByForeignId(ids.Concat(items.Select(i => i.ResearcherForeignId)).Distinct().ToList()).Select(e => e.ForeignId));

            return items.Where(i => !known.Contains(i.WorkForeignId) &&
                                    !known.Contains(i.ResearcherForeignId) &&
                                    _mergedWorks.PublishedWork(i.WorkForeignId) == null).ToList();
        }

        // Filed under the same researcher as in OpenAlexProvider: the first author in the library,
        // otherwise the first author. A work without a title or authors can't be added.
        private static ImportListItemInfo ToItem(WorkResource work, HashSet<string> researchers, ProviderDefinition list, int listWorks)
        {
            var authors = (work.Authorships ?? new List<AuthorshipResource>()).Select(a => a.Author).Where(a => a?.Id != null).ToList();
            var owner = authors.FirstOrDefault(a => researchers.Contains(OpenAlexProxy.ShortId(a.Id))) ?? authors.FirstOrDefault();

            if (owner == null || owner.DisplayName.IsNullOrWhiteSpace() || work.Title.IsNullOrWhiteSpace())
            {
                return null;
            }

            return new ImportListItemInfo
            {
                ImportListId = list.Id,
                ImportList = list.Name,
                Researcher = owner.DisplayName,
                ResearcherForeignId = OpenAlexProxy.ShortId(owner.Id),
                Work = work.Title,
                WorkForeignId = OpenAlexProxy.ShortId(work.Id),
                ListWorks = (ListWorksTypes)listWorks
            };
        }
    }
}
