using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Notifications.Synology
{
    public class SynologyException : ScholarrException
    {
        public SynologyException(string message)
            : base(message)
        {
        }

        public SynologyException(string message, params object[] args)
            : base(message, args)
        {
        }
    }
}
