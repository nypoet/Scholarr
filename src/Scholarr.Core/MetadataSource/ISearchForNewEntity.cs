using System.Collections.Generic;

namespace Scholarr.Core.MetadataSource
{
    public interface ISearchForNewEntity
    {
        List<object> SearchForNewEntity(string title);
    }
}
