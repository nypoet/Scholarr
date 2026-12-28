using System.Collections.Generic;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MediaFiles.Commands
{
    // Gives back the original PDFs, from before Scholarr wrote details into them (#155)
    public class RemovePdfDetailsCommand : Command
    {
        public List<int> Files { get; set; } = new ();

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }
}
