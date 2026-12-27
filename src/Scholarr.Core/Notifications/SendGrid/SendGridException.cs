using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.SendGrid
{
    public class SendGridException : ScholarrException
    {
        public SendGridException(string message)
            : base(message)
        {
        }

        public SendGridException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
