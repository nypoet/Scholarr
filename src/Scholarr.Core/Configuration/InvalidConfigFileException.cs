using System;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Configuration
{
    public class InvalidConfigFileException : ScholarrException
    {
        public InvalidConfigFileException(string message)
            : base(message)
        {
        }

        public InvalidConfigFileException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
