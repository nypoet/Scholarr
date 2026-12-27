using System;

namespace Scholarr.Common.Exceptions
{
    public class ScholarrStartupException : NzbDroneException
    {
        public ScholarrStartupException(string message, params object[] args)
            : base("Scholarr failed to start: " + string.Format(message, args))
        {
        }

        public ScholarrStartupException(string message)
            : base("Scholarr failed to start: " + message)
        {
        }

        public ScholarrStartupException()
            : base("Scholarr failed to start")
        {
        }

        public ScholarrStartupException(Exception innerException, string message, params object[] args)
            : base("Scholarr failed to start: " + string.Format(message, args), innerException)
        {
        }

        public ScholarrStartupException(Exception innerException, string message)
            : base("Scholarr failed to start: " + message, innerException)
        {
        }

        public ScholarrStartupException(Exception innerException)
            : base("Scholarr failed to start: " + innerException.Message)
        {
        }
    }
}
