using Scholarr.Common.Exceptions;

namespace Scholarr.Common.Disk
{
    public class NotParentException : ScholarrException
    {
        public NotParentException(string message, params object[] args)
            : base(message, args)
        {
        }

        public NotParentException(string message)
            : base(message)
        {
        }
    }
}
