using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Indexers.Exceptions
{
    public class UnsupportedFeedException : ScholarrException
    {
        public UnsupportedFeedException(string message, params object[] args)
            : base(message, args)
        {
        }

        public UnsupportedFeedException(string message)
            : base(message)
        {
        }
    }
}
