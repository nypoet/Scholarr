using System;
using Scholarr.Core.ThingiProvider.Status;

namespace Scholarr.Core.ImportLists
{
    public class ImportListStatus : ProviderStatusBase
    {
        public DateTime? LastInfoSync { get; set; }
    }
}
