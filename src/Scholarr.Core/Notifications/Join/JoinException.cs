using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Join
{
    public class JoinException : ScholarrException
    {
        public JoinException(string message)
            : base(message)
        {
        }

        public JoinException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
