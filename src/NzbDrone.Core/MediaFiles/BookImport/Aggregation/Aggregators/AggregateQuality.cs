using System.Linq;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.BookImport.Aggregation.Aggregators
{
    public class AggregateQuality : IAggregate<LocalBook>
    {
        public LocalBook Aggregate(LocalBook localTrack, bool otherFiles)
        {
            var quality = localTrack.FileTrackInfo?.Quality;

            if (quality == null)
            {
                quality = localTrack.FolderTrackInfo?.Quality;
            }

            if (quality == null)
            {
                quality = localTrack.DownloadClientBookInfo?.Quality;
            }

            // A PDF whose version the file doesn't tell takes it from the folder or the download
            // title when they do, e.g. a Direct download's "[Published Version, host]" (#52, #64)
            if (quality?.Quality == Quality.PDF)
            {
                quality = new[] { localTrack.FolderTrackInfo?.Quality, localTrack.DownloadClientBookInfo?.Quality }
                    .FirstOrDefault(q => q != null && IsKnownPdfVersion(q.Quality)) ?? quality;
            }

            localTrack.Quality = quality;
            return localTrack;
        }

        private static bool IsKnownPdfVersion(Quality quality)
        {
            return quality == Quality.PreprintPDF || quality == Quality.AcceptedPDF || quality == Quality.PublishedPDF;
        }
    }
}
