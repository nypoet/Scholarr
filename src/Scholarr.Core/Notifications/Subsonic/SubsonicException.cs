using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Subsonic
{
    public class SubsonicException : ScholarrException
    {
        public SubsonicException(string message)
            : base(message)
        {
        }

        public SubsonicException(string message, params object[] args)
            : base(message, args)
        {
        }
    }
}
