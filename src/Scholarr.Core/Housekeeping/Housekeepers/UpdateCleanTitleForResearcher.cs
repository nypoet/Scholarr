using System.Linq;
using Scholarr.Core.Books;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Housekeeping.Housekeepers
{
    public class UpdateCleanTitleForResearcher : IHousekeepingTask
    {
        private readonly IResearcherRepository _researcherRepository;

        public UpdateCleanTitleForResearcher(IResearcherRepository researcherRepository)
        {
            _researcherRepository = researcherRepository;
        }

        public void Clean()
        {
            var researchers = _researcherRepository.All().ToList();

            researchers.ForEach(s =>
            {
                var cleanName = s.Name.CleanResearcherName();
                if (s.CleanName != cleanName)
                {
                    s.CleanName = cleanName;
                    _researcherRepository.Update(s);
                }
            });
        }
    }
}
