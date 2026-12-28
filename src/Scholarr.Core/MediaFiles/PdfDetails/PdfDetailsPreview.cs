using System.Collections.Generic;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    // What writing the details would change in one file (#153)
    public class PdfDetailsPreview
    {
        public int WorkId { get; set; }
        public int WorkFileId { get; set; }
        public string Path { get; set; }
        public List<PdfDetailChange> Changes { get; set; } = new ();

        // Why the file would be left alone; finishes "because …"
        public string Skipped { get; set; }
    }

    public class PdfDetailChange
    {
        public PdfDetailField Field { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
    }

    public enum PdfDetailField
    {
        Title,
        WrittenBy,
        PublishedIn,
        Doi
    }
}
