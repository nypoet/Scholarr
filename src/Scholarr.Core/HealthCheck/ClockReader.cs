using System;
using System.Collections.Generic;
using System.Globalization;
using Scholarr.Common.Http;
using Scholarr.Common.Messaging;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.HealthCheck
{
    public interface IClockReader
    {
        // How far this clock is ahead, or less than zero when behind. Zero when it is right, or when nobody knows.
        TimeSpan Offset { get; }
    }

    public class ClockChangedEvent : IEvent
    {
    }

    // Compares the clock with the time in answers that Scholarr gets anyway (#164), so it never asks for it
    public class ClockReader : IClockReader, IHttpRequestInterceptor
    {
        // Less than this does no harm, and an answer can take a while
        public static readonly TimeSpan Allowed = TimeSpan.FromMinutes(10);

        // Not indexers and the like, whose own clock may be wrong
        private static readonly HashSet<string> Trusted = new (StringComparer.OrdinalIgnoreCase)
        {
            "api.openalex.org", "api.crossref.org", "export.arxiv.org", "api.github.com"
        };

        private readonly IEventAggregator _eventAggregator;
        private readonly Func<DateTime> _now;

        // Ticks of a counter that doesn't change when the clock is set
        private readonly Func<long> _counter;

        private volatile Reading _wrong;

        public ClockReader(IEventAggregator eventAggregator)
            : this(eventAggregator, () => DateTime.UtcNow, () => Environment.TickCount64)
        {
        }

        internal ClockReader(IEventAggregator eventAggregator, Func<DateTime> now, Func<long> counter)
        {
            _eventAggregator = eventAggregator;
            _now = now;
            _counter = counter;
        }

        public TimeSpan Offset
        {
            get
            {
                var reading = _wrong;

                if (reading == null)
                {
                    return TimeSpan.Zero;
                }

                // Notices that the clock was set right without waiting for another answer
                var offset = _now() - reading.Time.AddMilliseconds(_counter() - reading.Counter);

                if (offset.Duration() > Allowed)
                {
                    return offset;
                }

                _wrong = null;

                return TimeSpan.Zero;
            }
        }

        public HttpRequest PreRequest(HttpRequest request)
        {
            return request;
        }

        public HttpResponse PostResponse(HttpResponse response)
        {
            if (!Trusted.Contains(response.Request.Url.Host) ||
                !DateTime.TryParseExact(response.Headers.GetSingleValue("Date"), "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time))
            {
                return response;
            }

            // A copy from a cache says how old it is
            if (int.TryParse(response.Headers.GetSingleValue("Age"), out var age) && age > 0)
            {
                time = time.AddSeconds(age);
            }

            var wasWrong = _wrong != null;

            // Only a wrong clock is kept: this counter stops while a computer sleeps, which would look like one later
            var reading = (_now() - time).Duration() > Allowed ? new Reading(time, _counter()) : null;
            _wrong = reading;

            if (wasWrong != (reading != null))
            {
                _eventAggregator.PublishEvent(new ClockChangedEvent());
            }

            return response;
        }

        private sealed class Reading
        {
            public Reading(DateTime time, long counter)
            {
                Time = time;
                Counter = counter;
            }

            public DateTime Time { get; }
            public long Counter { get; }
        }
    }
}
