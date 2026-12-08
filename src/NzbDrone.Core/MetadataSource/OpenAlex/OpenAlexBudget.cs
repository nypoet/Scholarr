using System;
using System.Globalization;
using NzbDrone.Common.Http;

namespace NzbDrone.Core.MetadataSource.OpenAlex
{
    public class OpenAlexBudgetStatus
    {
        // Credits a day and credits left today; one request costs one or more credits
        public int? Limit { get; set; }
        public int? Remaining { get; set; }
        public decimal? LimitUsd { get; set; }
        public decimal? RemainingUsd { get; set; }
        public DateTime? ResetsAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public interface IOpenAlexBudget
    {
        OpenAlexBudgetStatus Current { get; }
        void Update(HttpHeader headers);
    }

    // OpenAlex reports the daily budget on every response (x-ratelimit-* headers). Scholarr keeps
    // the latest figures in memory for Settings > Metadata; they come back with the next request
    // after a restart, so they are not stored.
    public class OpenAlexBudget : IOpenAlexBudget
    {
        private static OpenAlexBudgetStatus _current = new ();

        public OpenAlexBudgetStatus Current => _current;

        public void Update(HttpHeader headers)
        {
            var remaining = Int(headers, "x-ratelimit-remaining");

            if (remaining == null)
            {
                return;
            }

            var reset = Int(headers, "x-ratelimit-reset");
            var now = DateTime.UtcNow;

            _current = new OpenAlexBudgetStatus
            {
                Limit = Int(headers, "x-ratelimit-limit"),
                Remaining = remaining,
                LimitUsd = Decimal(headers, "x-ratelimit-limit-usd"),
                RemainingUsd = Decimal(headers, "x-ratelimit-remaining-usd"),
                ResetsAt = reset.HasValue ? now.AddSeconds(reset.Value) : null,
                UpdatedAt = now
            };
        }

        public static void Reset()
        {
            _current = new OpenAlexBudgetStatus();
        }

        private static int? Int(HttpHeader headers, string name)
        {
            return int.TryParse(headers?.GetSingleValue(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value >= 0 ? value : null;
        }

        private static decimal? Decimal(HttpHeader headers, string name)
        {
            return decimal.TryParse(headers?.GetSingleValue(name), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0 ? value : null;
        }
    }
}
