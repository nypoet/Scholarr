using System.Net;
using Scholarr.Core.Exceptions;

namespace Scholarr.Core.Backup
{
    public class RestoreBackupFailedException : ScholarrClientException
    {
        public RestoreBackupFailedException(HttpStatusCode statusCode, string message, params object[] args)
            : base(statusCode, message, args)
        {
        }

        public RestoreBackupFailedException(HttpStatusCode statusCode, string message)
            : base(statusCode, message)
        {
        }
    }
}
