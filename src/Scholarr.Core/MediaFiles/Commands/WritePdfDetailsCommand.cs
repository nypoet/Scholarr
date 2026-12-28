using System.Collections.Generic;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MediaFiles.Commands
{
    public class WritePdfDetailsCommand : Command
    {
        public List<int> Files { get; set; } = new ();
        public bool FillGapsOnly { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }
}
