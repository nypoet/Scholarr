using System.Linq;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.MediaFiles.WorkImport.Aggregation.Aggregators
{
    public class AggregateQuality : IAggregate<LocalWork>
    {
        public LocalWork Aggregate(LocalWork localTrack, bool otherFiles)
        {
            var quality = localTrack.FileTrackInfo?.Quality;

            if (quality == null)
            {
                quality = localTrack.FolderTrackInfo?.Quality;
            }

            if (quality == null)
            {
                quality = localTrack.DownloadClientWorkInfo?.Quality;
            }

            // A PDF whose version the file doesn't tell takes it from the folder or the download
            // title when they do, e.g. a Direct download's "[Published Version, host]" (#52, #64)
            if (quality?.Quality == Quality.PDF)
            {
                quality = new[] { localTrack.FolderTrackInfo?.Quality, localTrack.DownloadClientWorkInfo?.Quality }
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
