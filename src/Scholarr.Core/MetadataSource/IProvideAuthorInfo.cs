using System;
using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource
{
    public interface IProvideAuthorInfo
    {
        Author GetAuthorInfo(string scholarrId, bool useCache = true);
        HashSet<string> GetChangedAuthors(DateTime startTime);
    }
}
