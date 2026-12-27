using System.Collections.Generic;
using RestSharp;
using Scholarr.Api.V1.Books;

namespace NzbDrone.Integration.Test.Client
{
    public class BookClient : ClientBase<BookResource>
    {
        public BookClient(IRestClient restClient, string apiKey)
            : base(restClient, apiKey, "book")
        {
        }

        public List<BookResource> GetBooksInAuthor(int authorId)
        {
            var request = BuildRequest("?authorId=" + authorId.ToString());
            return Get<List<BookResource>>(request);
        }
    }
}
