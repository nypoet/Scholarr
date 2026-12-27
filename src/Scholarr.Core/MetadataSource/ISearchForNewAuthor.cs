using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource
{
    public interface ISearchForNewAuthor
    {
        List<Author> SearchForNewAuthor(string title);
    }
}
