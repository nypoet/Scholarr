using System.Collections.Generic;
using RestSharp;
using Scholarr.Api.V1.Books;
using Scholarr.Http;

namespace Scholarr.Integration.Test.Client
{
    public class WantedClient : ClientBase<BookResource>
    {
        public WantedClient(IRestClient restClient, string apiKey, string resource)
            : base(restClient, apiKey, resource)
        {
        }

        public PagingResource<BookResource> GetPagedIncludeResearcher(int pageNumber, int pageSize, string sortKey, string sortDir, string filterKey = null, string filterValue = null, bool includeResearcher = true)
        {
            var request = BuildRequest();
            request.AddParameter("page", pageNumber);
            request.AddParameter("pageSize", pageSize);
            request.AddParameter("sortKey", sortKey);
            request.AddParameter("sortDir", sortDir);

            if (filterKey != null && filterValue != null)
            {
                request.AddParameter("filterKey", filterKey);
                request.AddParameter("filterValue", filterValue);
            }

            request.AddParameter("includeAuthor", includeResearcher);

            return Get<PagingResource<BookResource>>(request);
        }

        public List<BookResource> GetWorksInResearcher(int researcherId)
        {
            var request = BuildRequest("?authorId=" + researcherId.ToString());
            return Get<List<BookResource>>(request);
        }
    }
}
