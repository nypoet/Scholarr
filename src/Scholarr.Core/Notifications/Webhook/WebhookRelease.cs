using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Notifications.Webhook
{
    public class WebhookRelease
    {
        public WebhookRelease()
        {
        }

        public WebhookRelease(QualityModel quality, RemoteWork remoteWork)
        {
            Quality = quality.Quality.Name;
            QualityVersion = quality.Revision.Version;
            ReleaseGroup = remoteWork.ParsedWorkInfo.ReleaseGroup;
            ReleaseTitle = remoteWork.Release.Title;
            Indexer = remoteWork.Release.Indexer;
            Size = remoteWork.Release.Size;
            CustomFormats = remoteWork.CustomFormats?.Select(x => x.Name).ToList();
            CustomFormatScore = remoteWork.CustomFormatScore;
        }

        public string Quality { get; set; }
        public int QualityVersion { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseTitle { get; set; }
        public string Indexer { get; set; }
        public long Size { get; set; }
        public int CustomFormatScore { get; set; }
        public List<string> CustomFormats { get; set; }
    }
}
