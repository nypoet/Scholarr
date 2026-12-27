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

        public List<BookResource> GetWorksInAuthor(int authorId)
        {
            var request = BuildRequest("?authorId=" + authorId.ToString());
            return Get<List<BookResource>>(request);
        }
    }
}
