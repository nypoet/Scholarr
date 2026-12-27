using System;
using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MetadataSource
{
    public interface IProvideResearcherInfo
    {
        Researcher GetResearcherInfo(string scholarrId, bool useCache = true);
        HashSet<string> GetChangedResearchers(DateTime startTime);
    }
}
