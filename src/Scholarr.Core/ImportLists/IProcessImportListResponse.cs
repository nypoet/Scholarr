using System.Collections.Generic;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.ImportLists
{
    public interface IParseImportListResponse
    {
        IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse);
    }
}
