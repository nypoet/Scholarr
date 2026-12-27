using System.Collections.Generic;
using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Parser.Model;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Parse
{
    public class ParseResource : RestResource
    {
        public string Title { get; set; }
        public ParsedBookInfo ParsedBookInfo { get; set; }
        public AuthorResource Author { get; set; }
        public List<BookResource> Books { get; set; }
    }
}
