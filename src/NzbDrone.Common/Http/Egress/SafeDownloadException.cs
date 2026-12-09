using System;

namespace NzbDrone.Common.Http.Egress
{
    // Names the host, never the whole link: links can carry access tokens
    public class SafeDownloadException : Exception
    {
        public SafeDownloadException(string host, string message, bool isRefused, Exception innerException = null)
            : base(message, innerException)
        {
            Host = host;
            IsRefused = isRefused;
        }

        public string Host { get; }

        // True when the egress rules refused the link; false when the download itself failed
        public bool IsRefused { get; }
    }
}
