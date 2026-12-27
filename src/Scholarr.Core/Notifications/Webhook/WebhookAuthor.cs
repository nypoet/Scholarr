using Scholarr.Core.Books;

namespace Scholarr.Core.Notifications.Webhook
{
    public class WebhookAuthor
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }
        public string OpenAlexId { get; set; }

        public WebhookAuthor()
        {
        }

        public WebhookAuthor(Researcher researcher)
        {
            Id = researcher.Id;
            Name = researcher.Name;
            Path = researcher.Path;
            OpenAlexId = researcher.Metadata.Value.ForeignResearcherId;
        }
    }
}
