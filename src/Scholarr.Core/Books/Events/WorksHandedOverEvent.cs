using System.Collections.Generic;
using Scholarr.Common.Messaging;

namespace Scholarr.Core.Books.Events
{
    // Shared works have a new home researcher. Whatever is stored per researcher follows its work.
    public class WorksHandedOverEvent : IEvent
    {
        public List<Work> Books { get; private set; }
        public Researcher From { get; private set; }
        public Researcher To { get; private set; }

        public WorksHandedOverEvent(List<Work> works, Researcher from, Researcher to)
        {
            Books = works;
            From = from;
            To = to;
        }
    }
}
