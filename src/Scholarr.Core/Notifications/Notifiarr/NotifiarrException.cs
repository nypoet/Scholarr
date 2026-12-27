using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Notifiarr
{
    public class NotifiarrException : ScholarrException
    {
        public NotifiarrException(string message)
            : base(message)
        {
        }

        public NotifiarrException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
