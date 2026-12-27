using System;

namespace Scholarr.Common.Exceptions
{
    public abstract class ScholarrException : ApplicationException
    {
        protected ScholarrException(string message, params object[] args)
            : base(string.Format(message, args))
        {
        }

        protected ScholarrException(string message)
            : base(message)
        {
        }

        protected ScholarrException(string message, Exception innerException, params object[] args)
            : base(string.Format(message, args), innerException)
        {
        }

        protected ScholarrException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
