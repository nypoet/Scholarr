using System.Collections.Generic;
using System.Collections.ObjectModel;
using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    public class WorkInfoRefreshedEvent : IEvent
    {
        public Author Author { get; set; }
        public ReadOnlyCollection<Work> Added { get; private set; }

        public ReadOnlyCollection<Work> Updated { get; private set; }
        public ReadOnlyCollection<Work> Removed { get; private set; }

        public WorkInfoRefreshedEvent(Author author, IList<Work> added, IList<Work> updated, IList<Work> removed)
        {
            Author = author;
            Added = new ReadOnlyCollection<Work>(added);
            Updated = new ReadOnlyCollection<Work>(updated);
            Removed = new ReadOnlyCollection<Work>(removed);
        }
    }
}
