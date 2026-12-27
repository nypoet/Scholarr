using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource
{
    public interface ISearchForNewBook
    {
        List<Book> SearchForNewBook(string title, string author, bool getAllEditions = true);
        List<Book> SearchByIsbn(string isbn);
        List<Book> SearchByAsin(string asin);
        List<Book> SearchByDoi(string doi);
        List<Book> SearchByOpenAlexId(string workId);
    }
}
