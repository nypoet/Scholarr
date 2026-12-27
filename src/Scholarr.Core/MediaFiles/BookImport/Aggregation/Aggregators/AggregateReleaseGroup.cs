using Scholarr.Common.Extensions;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.BookImport.Aggregation.Aggregators
{
    public class AggregateReleaseGroup : IAggregate<LocalBook>
    {
        public LocalBook Aggregate(LocalBook localTrack, bool otherFiles)
        {
            var releaseGroup = localTrack.DownloadClientBookInfo?.ReleaseGroup;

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
