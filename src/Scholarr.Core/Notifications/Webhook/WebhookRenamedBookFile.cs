using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Notifications.Webhook
{
    public class WebhookRenamedBookFile : WebhookBookFile
    {
        public WebhookRenamedBookFile(RenamedWorkFile renamedMovie)
            : base(renamedMovie.WorkFile)
        {
            PreviousPath = renamedMovie.PreviousPath;
        }

        public string PreviousPath { get; set; }
    }
}
