using System.Collections.Generic;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Books.Commands
{
    // Files works under another of their library researchers (#95)
    public class MoveWorksCommand : Command
    {
        public List<int> BookIds { get; set; } = new ();
        public int AuthorId { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }
}
