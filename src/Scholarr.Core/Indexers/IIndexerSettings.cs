using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.Indexers
{
    public interface IIndexerSettings : IProviderConfig
    {
        string BaseUrl { get; set; }
        int? EarlyReleaseLimit { get; set; }
    }
}
