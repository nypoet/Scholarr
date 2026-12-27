using System.Collections.Generic;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Indexers
{
    public interface IParseIndexerResponse
    {
        IList<ReleaseInfo> ParseResponse(IndexerResponse indexerResponse);
    }
}
