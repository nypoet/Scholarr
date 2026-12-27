using Scholarr.Core.Books;

namespace Scholarr.Core.Notifications.Webhook
{
    public class WebhookBookEdition
    {
        public WebhookBookEdition(WorkVersion workVersion)
        {
            OpenAlexId = workVersion.ForeignEditionId;
            Title = workVersion.Title;
            Asin = workVersion.Asin;
            Isbn13 = workVersion.Isbn13;
        }

        public string Title { get; set; }
        public string OpenAlexId { get; set; }
        public string Asin { get; set; }
        public string Isbn13 { get; set; }
    }
}
