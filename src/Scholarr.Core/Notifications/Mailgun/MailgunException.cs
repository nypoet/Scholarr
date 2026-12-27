using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Mailgun
{
    public class MailgunException : NzbDroneException
    {
        public MailgunException(string message)
            : base(message)
        {
        }

        public MailgunException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
