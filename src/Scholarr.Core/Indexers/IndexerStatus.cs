using Scholarr.Core.Parser.Model;
using Scholarr.Core.ThingiProvider.Status;

namespace Scholarr.Core.Indexers
{
    public class IndexerStatus : ProviderStatusBase
    {
        public ReleaseInfo LastRssSyncReleaseInfo { get; set; }
    }
}
