using NzbDrone.Core.Books;

namespace NzbDrone.Core.Notifications.Webhook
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

        public WebhookAuthor(Author author)
        {
            Id = author.Id;
            Name = author.Name;
            Path = author.Path;
            OpenAlexId = author.Metadata.Value.ForeignAuthorId;
        }
    }
}
