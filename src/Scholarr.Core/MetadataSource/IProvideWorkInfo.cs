using System;
using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource
{
    public interface IProvideWorkInfo
    {
        Tuple<string, Work, List<ResearcherMetadata>> GetWorkInfo(string id);
    }
}
