using System;
using Scholarr.Core.Datastore;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Download.Pending
{
    public class PendingRelease : ModelBase
    {
        public int ResearcherId { get; set; }
        public string Title { get; set; }
        public DateTime Added { get; set; }
        public ParsedWorkInfo ParsedWorkInfo { get; set; }
        public ReleaseInfo Release { get; set; }
        public PendingReleaseReason Reason { get; set; }
        public PendingReleaseAdditionalInfo AdditionalInfo { get; set; }

        //Not persisted
        public RemoteWork RemoteWork { get; set; }
    }

    public class PendingReleaseAdditionalInfo
    {
        public ReleaseSourceType ReleaseSource { get; set; }
    }
}
