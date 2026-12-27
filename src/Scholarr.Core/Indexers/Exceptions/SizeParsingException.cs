using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Indexers.Exceptions
{
    public class SizeParsingException : ScholarrException
    {
        public SizeParsingException(string message, params object[] args)
            : base(message, args)
        {
        }
    }
}
