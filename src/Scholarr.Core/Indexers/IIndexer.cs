using System.Collections.Generic;
using System.Threading.Tasks;
using Scholarr.Common.Http;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Indexers
{
    public interface IIndexer : IProvider
    {
        bool SupportsRss { get; }
        bool SupportsSearch { get; }
        DownloadProtocol Protocol { get; }

        Task<IList<ReleaseInfo>> FetchRecent();
        Task<IList<ReleaseInfo>> Fetch(WorkSearchCriteria searchCriteria);
        Task<IList<ReleaseInfo>> Fetch(ResearcherSearchCriteria searchCriteria);
        HttpRequest GetDownloadRequest(string link);
    }
}
