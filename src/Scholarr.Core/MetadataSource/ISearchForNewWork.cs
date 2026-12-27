using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource
{
    public interface ISearchForNewWork
    {
        List<Work> SearchForNewWork(string title, string researcher, bool getAllWorkVersions = true);
        List<Work> SearchByIsbn(string isbn);
        List<Work> SearchByAsin(string asin);
        List<Work> SearchByDoi(string doi);
        List<Work> SearchByOpenAlexId(string workId);
    }
}
