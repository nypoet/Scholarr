using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Organizer
{
    public class NamingFormatException : ScholarrException
    {
        public NamingFormatException(string message, params object[] args)
            : base(message, args)
        {
        }

        public NamingFormatException(string message)
            : base(message)
        {
        }
    }
}
