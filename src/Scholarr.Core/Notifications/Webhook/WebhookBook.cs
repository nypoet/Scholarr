using System;
using System.Linq;
using Scholarr.Core.Books;

namespace Scholarr.Core.Notifications.Webhook
{
    public class WebhookBook
    {
        public WebhookBook()
        {
        }

        public WebhookBook(Work work)
        {
            Id = work.Id;
            OpenAlexId = work.ForeignWorkId;
            Title = work.Title;
            ReleaseDate = work.ReleaseDate;
            Edition = new WebhookBookEdition(work.Versions.Value.Single(e => e.Monitored));
        }

        public int Id { get; set; }
        public string OpenAlexId { get; set; }
        public string Title { get; set; }
        public WebhookBookEdition Edition { get; set; }
        public DateTime? ReleaseDate { get; set; }
    }
}
