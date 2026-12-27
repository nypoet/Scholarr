using System.Collections.Generic;
using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.ImportLists
{
    public class ImportListSyncCompleteEvent : IEvent
    {
        public List<Work> ProcessedDecisions { get; private set; }

        public ImportListSyncCompleteEvent(List<Work> processedDecisions)
        {
            ProcessedDecisions = processedDecisions;
        }
    }
}
