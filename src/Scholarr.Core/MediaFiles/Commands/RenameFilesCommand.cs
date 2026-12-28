using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MediaFiles.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class RenameFilesCommand : Command
    {
        [JsonPropertyName("authorId")]
        public int ResearcherId { get; set; }

        public List<int> Files { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;

        public RenameFilesCommand()
        {
        }

        public RenameFilesCommand(int researcherId, List<int> files)
        {
            ResearcherId = researcherId;
            Files = files;
        }
    }
}
