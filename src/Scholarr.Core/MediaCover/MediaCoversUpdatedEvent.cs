using Scholarr.Common.Messaging;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaCover
{
    public class MediaCoversUpdatedEvent : IEvent
    {
        public Author Author { get; set; }
        public Work Work { get; set; }

        public MediaCoversUpdatedEvent(Author author)
        {
            Author = author;
        }

        public MediaCoversUpdatedEvent(Work work)
        {
            Work = work;
        }
    }
}
