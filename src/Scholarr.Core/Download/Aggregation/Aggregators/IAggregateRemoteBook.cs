using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Download.Aggregation.Aggregators
{
    public interface IAggregateRemoteBook
    {
        RemoteBook Aggregate(RemoteBook remoteBook);
    }
}
