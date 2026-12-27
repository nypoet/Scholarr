using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.Books;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Search
{
    public class SearchResource : RestResource
    {
        public string ForeignId { get; set; }
        public AuthorResource Author { get; set; }
        public BookResource Book { get; set; }
    }
}
