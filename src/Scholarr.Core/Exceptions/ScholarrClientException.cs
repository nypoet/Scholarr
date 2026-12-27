using System;
using System.Net;
using Scholarr.Common.Exceptions;

namespace Scholarr.Core.Exceptions
{
    public class ScholarrClientException : ScholarrException
    {
        public HttpStatusCode StatusCode { get; private set; }

        public ScholarrClientException(HttpStatusCode statusCode, string message, params object[] args)
            : base(message, args)
        {
            StatusCode = statusCode;
        }

        public ScholarrClientException(HttpStatusCode statusCode, string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
            StatusCode = statusCode;
        }

        public ScholarrClientException(HttpStatusCode statusCode, string message)
            : base(message)
        {
            StatusCode = statusCode;
        }
    }
}
