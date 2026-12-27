using Scholarr.Core.IndexerSearch.Definitions;

namespace Scholarr.Core.Indexers
{
    public interface IIndexerRequestGenerator
    {
        IndexerPageableRequestChain GetRecentRequests();
        IndexerPageableRequestChain GetSearchRequests(BookSearchCriteria searchCriteria);
        IndexerPageableRequestChain GetSearchRequests(AuthorSearchCriteria searchCriteria);
    }
}
