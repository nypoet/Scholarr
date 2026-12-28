using System.Collections.Generic;
using System.Text.Json.Serialization;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.MediaFiles.Commands
{
    // JsonPropertyName keeps the names /api/v1 has for these
    public class RescanFoldersCommand : Command
    {
        public RescanFoldersCommand()
        {
            // These are the settings used in the scheduled task. Only the button on the Unmapped Files
            // page adds researchers (#140).
            Filter = FilterFilesType.Known;
            AddNewResearchers = false;
        }

        public RescanFoldersCommand(List<string> folders, FilterFilesType filter, bool addNewResearchers, List<int> researcherIds)
        {
            Folders = folders;
            Filter = filter;
            AddNewResearchers = addNewResearchers;
            ResearcherIds = researcherIds;
        }

        public List<string> Folders { get; set; }
        public FilterFilesType Filter { get; set; }

        [JsonPropertyName("addNewAuthors")]
        public bool AddNewResearchers { get; set; }

        [JsonPropertyName("authorIds")]
        public List<int> ResearcherIds { get; set; }

        // The foreign IDs of the researchers the user chose to add; everyone when null
        public List<string> AddOnly { get; set; }

        public override bool SendUpdatesToClient => true;
        public override bool RequiresDiskAccess => true;
    }
}
