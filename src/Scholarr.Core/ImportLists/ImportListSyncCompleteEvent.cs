using System.Collections.Generic;
using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.ImportLists
{
    public class ImportListSyncCompleteEvent : IEvent
    {
        public List<Book> ProcessedDecisions { get; private set; }

        public ImportListSyncCompleteEvent(List<Book> processedDecisions)
        {
            ProcessedDecisions = processedDecisions;
        }
    }
}
