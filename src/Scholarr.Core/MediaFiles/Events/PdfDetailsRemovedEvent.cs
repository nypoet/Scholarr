using Scholarr.Common.Messaging;

namespace Scholarr.Core.MediaFiles.Events
{
    public class PdfDetailsRemovedEvent : IEvent
    {
        public WorkFile WorkFile { get; private set; }

        public PdfDetailsRemovedEvent(WorkFile workFile)
        {
            WorkFile = workFile;
        }
    }
}
