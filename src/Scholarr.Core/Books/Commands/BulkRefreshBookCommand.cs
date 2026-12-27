using System.Collections.Generic;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    public class BulkRefreshBookCommand : Command
    {
        public BulkRefreshBookCommand()
        {
        }

        public BulkRefreshBookCommand(List<int> workIds)
        {
            BookIds = workIds;
        }

        public List<int> BookIds { get; set; }

        public override bool SendUpdatesToClient => true;
    }
}
