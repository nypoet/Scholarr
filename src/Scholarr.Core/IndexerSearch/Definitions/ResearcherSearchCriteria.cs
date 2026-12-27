namespace Scholarr.Core.IndexerSearch.Definitions
{
    public class ResearcherSearchCriteria : SearchCriteriaBase
    {
        public override string ToString()
        {
            return $"[{Researcher.Name}]";
        }
    }
}
