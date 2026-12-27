using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.PushBullet
{
    public class PushBulletException : ScholarrException
    {
        public PushBulletException(string message)
            : base(message)
        {
        }

        public PushBulletException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
