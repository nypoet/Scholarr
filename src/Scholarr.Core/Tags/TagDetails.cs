using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.Tags
{
    public class TagDetails : ModelBase
    {
        public string Label { get; set; }
        public List<int> ResearcherIds { get; set; }
        public List<int> NotificationIds { get; set; }
        public List<int> RestrictionIds { get; set; }
        public List<int> DelayProfileIds { get; set; }
        public List<int> ImportListIds { get; set; }
        public List<int> IndexerIds { get; set; }
        public List<int> RootFolderIds { get; set; }
        public List<int> DownloadClientIds { get; set; }

        public bool InUse => ResearcherIds.Any() ||
                             NotificationIds.Any() ||
                             RestrictionIds.Any() ||
                             DelayProfileIds.Any() ||
                             ImportListIds.Any() ||
                             IndexerIds.Any() ||
                             RootFolderIds.Any() ||
                             DownloadClientIds.Any();
    }
}
