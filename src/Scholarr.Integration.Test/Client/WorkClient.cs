using System.Collections.Generic;
using RestSharp;
using Scholarr.Api.V1.Books;

namespace Scholarr.Integration.Test.Client
{
    public class WorkClient : ClientBase<BookResource>
    {
        public WorkClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey, "book")
        {
        }

        public List<BookResource> GetWorksInResearcher(int researcherId)
        {
            var request = BuildRequest("?authorId=" + researcherId.ToString());
            return Get<List<BookResource>>(request);
        }
    }
}
