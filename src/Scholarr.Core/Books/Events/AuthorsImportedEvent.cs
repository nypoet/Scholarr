using System.Collections.Generic;
using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class AuthorsImportedEvent : IEvent
    {
        public List<int> AuthorIds { get; private set; }
        public bool DoRefresh { get; private set; }

        public AuthorsImportedEvent(List<int> authorIds, bool doRefresh = true)
        {
            AuthorIds = authorIds;
            DoRefresh = doRefresh;
        }
    }
}
