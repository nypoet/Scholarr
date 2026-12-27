using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Plex
{
    public class PlexVersionException : ScholarrException
    {
        public PlexVersionException(string message)
            : base(message)
        {
        }

        public PlexVersionException(string message, params object[] args)
            : base(message, args)
        {
        }
    }
}
