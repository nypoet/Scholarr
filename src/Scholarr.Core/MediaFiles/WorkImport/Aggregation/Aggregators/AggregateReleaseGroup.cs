using Scholarr.Common.Extensions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Aggregation.Aggregators
{
    public class AggregateReleaseGroup : IAggregate<LocalWork>
    {
        public LocalWork Aggregate(LocalWork localTrack, bool otherFiles)
        {
            var releaseGroup = localTrack.DownloadClientWorkInfo?.ReleaseGroup;

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = localTrack.FolderTrackInfo?.ReleaseGroup;
            }

            if (releaseGroup.IsNullOrWhiteSpace())
            {
                releaseGroup = localTrack.FileTrackInfo?.ReleaseGroup;
            }

            localTrack.ReleaseGroup = releaseGroup;

            return localTrack;
        }
    }
}
