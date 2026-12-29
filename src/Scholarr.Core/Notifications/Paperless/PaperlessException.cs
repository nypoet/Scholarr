using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Paperless
{
    public class PaperlessException : ScholarrException
    {
        public PaperlessException(string message, params object[] args)
            : base(message, args)
        {
        }

        public PaperlessException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
