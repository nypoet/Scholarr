using Scholarr.Common.Exceptions;

namespace Scholarr.Mono.Disk
{
    public class LinuxPermissionsException : ScholarrException
    {
        public LinuxPermissionsException(string message, params object[] args)
            : base(message, args)
        {
        }

        public LinuxPermissionsException(string message)
            : base(message)
        {
        }
    }
}
