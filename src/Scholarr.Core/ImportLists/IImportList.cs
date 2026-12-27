using System;
using System.Collections.Generic;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.ThingiProvider;

namespace Scholarr.Core.ImportLists
{
    public interface IImportList : IProvider
    {
        ImportListType ListType { get; }
        TimeSpan MinRefreshInterval { get; }
        IList<ImportListItemInfo> Fetch();
    }
}
