using System;
using System.Collections.Concurrent;
using System.Net;
using System.Threading;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Common.TPL;

namespace NzbDrone.Core.MetadataSource
{
    // How hard Scholarr may call one metadata provider. One instance per provider; the limits
    // apply across the whole app, whichever job or request makes the call.
    public class ProviderLimits
    {
        public ProviderLimits(string name, TimeSpan minInterval, int maxConcurrent = 0)
        {
            Name = name;
            MinInterval = minInterval;
            MaxConcurrent = maxConcurrent;
        }

        public string Name { get; }

        // Least time between the starts of two requests
        public TimeSpan MinInterval { get; }

        // Requests in flight at once; 0 means no limit beyond MinInterval
        public int MaxConcurrent { get; }

        public int MaxAttempts { get; init; } = 4;

        // A wait longer than this (such as a daily budget running out) is not slept through:
        // the provider is paused until then and calls fail fast with MetadataProviderException
        public TimeSpan MaxRetryWait { get; init; } = TimeSpan.FromMinutes(1);
    }

    public interface IProviderHttpClient
    {
        HttpResponse Execute(ProviderLimits limits, HttpRequest request);
    }

    public class ProviderHttpClient : IProviderHttpClient
    {
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> InFlight = new ();
        private static readonly ConcurrentDictionary<string, DateTime> PausedUntil = new ();

        private readonly IHttpClient _httpClient;
        private readonly IRateLimitService _rateLimitService;
        private readonly Logger _logger;

        public ProviderHttpClient(IHttpClient httpClient, IRateLimitService rateLimitService, Logger logger)
        {
            _httpClient = httpClient;
            _rateLimitService = rateLimitService;
            _logger = logger;
        }

        // Replaced in tests so retries do not really wait
        public Action<TimeSpan> Sleep { get; set; } = Thread.Sleep;

        public HttpResponse Execute(ProviderLimits limits, HttpRequest request)
        {
            for (var attempt = 1; ; attempt++)
            {
                if (PausedUntil.TryGetValue(limits.Name, out var until) && until > DateTime.UtcNow)
                {
                    throw new MetadataProviderException("{0} is paused until {1:u} after it asked Scholarr to wait", limits.Name, until);
                }

                TimeSpan wait;

                try
                {
                    return Send(limits, request);
                }
                catch (TooManyRequestsException ex)
                {
                    wait = ex.RetryAfter > TimeSpan.Zero ? ex.RetryAfter : Backoff(attempt);
                }
                catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.ServiceUnavailable)
                {
                    var retryAfter = ex.Response.Headers.GetSingleValue("Retry-After");
                    wait = int.TryParse(retryAfter, out var seconds) ? TimeSpan.FromSeconds(seconds) : Backoff(attempt);
                }

                if (wait > limits.MaxRetryWait)
                {
                    PausedUntil[limits.Name] = DateTime.UtcNow.Add(wait);
                    throw new MetadataProviderException("{0} asked Scholarr to wait {1}; pausing it until then", limits.Name, wait);
                }

                if (attempt >= limits.MaxAttempts)
                {
                    throw new MetadataProviderException("{0} is not answering (tried {1} times)", limits.Name, attempt);
                }

                _logger.Debug("{0} asked Scholarr to slow down; retrying in {1:0.0}s", limits.Name, wait.TotalSeconds);
                Sleep(wait);
            }
        }

        // The provider's connection slot, shared with anything else that talks to the same host
        // (the Direct client fetching arXiv PDFs, #64); null when the provider has no limit
        public static SemaphoreSlim ConnectionSlot(ProviderLimits limits)
        {
            return limits.MaxConcurrent > 0 ? InFlight.GetOrAdd(limits.Name, _ => new SemaphoreSlim(limits.MaxConcurrent)) : null;
        }

        // For tests: forget pauses from earlier calls
        public static void ResetPauses()
        {
            PausedUntil.Clear();
        }

        private HttpResponse Send(ProviderLimits limits, HttpRequest request)
        {
            var slot = ConnectionSlot(limits);

            slot?.Wait();

            try
            {
                _rateLimitService.WaitAndPulse(limits.Name, limits.MinInterval);

                return _httpClient.Execute(request);
            }
            finally
            {
                slot?.Release();
            }
        }

        // 2, 4, 8 ... seconds, plus up to a second of jitter so clients that failed together do not retry together
        private static TimeSpan Backoff(int attempt)
        {
            return TimeSpan.FromSeconds(Math.Pow(2, attempt) + Random.Shared.NextDouble());
        }
    }
}
