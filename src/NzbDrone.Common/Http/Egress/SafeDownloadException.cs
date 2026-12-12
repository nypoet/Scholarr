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

        // The HTTP status when the host answered with an error, and how long it asked us to wait
        public int? StatusCode { get; init; }
        public TimeSpan? RetryAfter { get; init; }

        // True when the link or a redirect was refused only because it uses plain http (#76)
        public bool IsPlainHttp { get; init; }
    }
}
