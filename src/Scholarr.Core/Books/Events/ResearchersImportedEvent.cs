using System.Collections.Generic;
using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class ResearchersImportedEvent : IEvent
    {
        public List<int> ResearcherIds { get; private set; }
        public bool DoRefresh { get; private set; }

        public ResearchersImportedEvent(List<int> researcherIds, bool doRefresh = true)
        {
            ResearcherIds = researcherIds;
            DoRefresh = doRefresh;
        }
    }
}
