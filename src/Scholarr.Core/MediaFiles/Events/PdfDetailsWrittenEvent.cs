using Scholarr.Common.Messaging;
using Scholarr.Core.MediaFiles.PdfDetails;

namespace Scholarr.Core.MediaFiles.Events
{
    public class PdfDetailsWrittenEvent : IEvent
    {
        public WorkFile WorkFile { get; private set; }
        public PaperDetails Details { get; private set; }

        public PdfDetailsWrittenEvent(WorkFile workFile, PaperDetails details)
        {
            WorkFile = workFile;
            Details = details;
        }
    }
}
