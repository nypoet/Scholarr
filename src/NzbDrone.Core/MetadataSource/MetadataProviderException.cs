using System;
using System.Net;
using NzbDrone.Core.Exceptions;

namespace NzbDrone.Core.MetadataSource
{
    // A metadata provider could not answer: it is not configured, unreachable or returned an error.
    // This is never a "not found": callers must not treat it as the item having been removed.
    public class MetadataProviderException : NzbDroneClientException
    {
        public MetadataProviderException(string message)
            : base(HttpStatusCode.ServiceUnavailable, message)
        {
        }

        public MetadataProviderException(string message, params object[] args)
            : base(HttpStatusCode.ServiceUnavailable, message, args)
        {
        }

        public MetadataProviderException(string message, Exception innerException, params object[] args)
            : base(HttpStatusCode.ServiceUnavailable, message, innerException, args)
        {
        }
    }
}
