using System.Collections.Generic;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MediaFiles.Commands
{
    public class RenameFilesCommand : Command
    {
        public int AuthorId { get; set; }
        public List<int> Files { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;

        public RenameFilesCommand()
        {
        }

        public RenameFilesCommand(int researcherId, List<int> files)
        {
            AuthorId = researcherId;
            Files = files;
        }
    }
}
