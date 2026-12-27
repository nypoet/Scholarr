using Scholarr.Core.IndexerSearch.Definitions;

namespace Scholarr.Core.Indexers
{
    public interface IIndexerRequestGenerator
    {
        IndexerPageableRequestChain GetRecentRequests();
        IndexerPageableRequestChain GetSearchRequests(WorkSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(ResearcherSearchCriteria searchCriteria);
    }
}
