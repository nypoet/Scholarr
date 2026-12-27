using System;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Notifications.Webhook
{
    public class WebhookBookFile
    {
        public WebhookBookFile()
        {
        }

        public WebhookBookFile(WorkFile workFile)
        {
            Id = workFile.Id;
            Path = workFile.Path;
            Quality = workFile.Quality.Quality.Name;
            QualityVersion = workFile.Quality.Revision.Version;
            ReleaseGroup = workFile.ReleaseGroup;
            SceneName = workFile.SceneName;
            Size = workFile.Size;
            DateAdded = workFile.DateAdded;
        }

        public int Id { get; set; }
        public string Path { get; set; }
        public string Quality { get; set; }
        public int QualityVersion { get; set; }
        public string ReleaseGroup { get; set; }
        public string SceneName { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
    }
}
