using System.Collections.Generic;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    public class BulkRefreshAuthorCommand : Command
    {
        public BulkRefreshAuthorCommand()
        {
        }

        public BulkRefreshAuthorCommand(List<int> researcherIds, bool areNewResearchers = false)
        {
            AuthorIds = researcherIds;
            AreNewAuthors = areNewResearchers;
        }

        public List<int> AuthorIds { get; set; }
        public bool AreNewAuthors { get; set; }

        public override bool SendUpdatesToClient => true;

        public override bool UpdateScheduledTask => false;
    }
}
