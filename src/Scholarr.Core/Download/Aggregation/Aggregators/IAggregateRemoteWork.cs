using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Download.Aggregation.Aggregators
{
    public interface IAggregateRemoteWork
    {
        RemoteWork Aggregate(RemoteWork remoteWork);
    }
}
