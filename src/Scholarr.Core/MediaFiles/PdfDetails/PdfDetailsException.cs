using System;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    // Why a PDF was left as it is; the message finishes "because …"
    public class PdfDetailsException : Exception
    {
        public PdfDetailsException(string message)
            : base(message)
        {
        }
    }
}
