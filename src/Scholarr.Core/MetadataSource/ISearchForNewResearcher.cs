using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource
{
    public interface ISearchForNewResearcher
    {
        List<Researcher> SearchForNewResearcher(string title);
    }
}
