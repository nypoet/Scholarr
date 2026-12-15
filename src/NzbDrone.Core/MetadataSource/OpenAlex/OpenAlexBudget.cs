using System;
using System.Globalization;
using System.Text.Json;
using NzbDrone.Common.Http;
using NzbDrone.Common.Messaging;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Messaging.Events;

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

        // Bought credit left, spent only once the free budget is gone (#79)
        public decimal? PrepaidRemainingUsd { get; set; }
        public decimal PrepaidSpentTodayUsd { get; set; }
        public decimal PrepaidCapUsd { get; set; }
        public int CachedPdfsToday { get; set; }

        public OpenAlexBudgetStatus Copy()
        {
            return (OpenAlexBudgetStatus)MemberwiseClone();
        }
    }

    public interface IOpenAlexBudget
    {
        OpenAlexBudgetStatus Current { get; }
        void Update(HttpHeader headers);

        // A cached PDF was downloaded; its cost comes with no budget headers
        void RecordCachedPdf();

        // Whether a cached PDF ($0.01) would leave Scholarr less than the reserve for metadata today
        bool CachedPdfsStopped { get; }

        // Whether the free budget is gone and today's prepaid cap is used up
        bool MetadataPaused { get; }
    }

    // Sent when cached PDFs stop or metadata pauses, or either resumes, so the health check runs
    public class OpenAlexBudgetChangedEvent : IEvent
    {
    }

    // OpenAlex reports the daily budget on every response (x-ratelimit-* headers). The free budget
    // ($1 a day with a key) is spent first; bought (prepaid) credit only once it is gone (#79).
    // Scholarr may spend the free budget left plus prepaid credit up to the daily cap in
    // Settings > Metadata, $0 by default. Cached PDFs (#69) stop when one would leave less than
    // $0.25 of that for metadata; metadata calls pause when the free budget is gone and the cap is
    // used up. The latest figures are kept in memory; the day's prepaid spending and cached PDF
    // count are stored, so a restart doesn't reset the cap. Figures from before the reset time
    // no longer count, so nothing stays paused past the reset.
    public class OpenAlexBudget : IOpenAlexBudget
    {
        public const decimal ReserveUsd = 0.25m;
        public const decimal CachedPdfUsd = 0.01m;
        public const decimal MetadataFloorUsd = 0.01m;
        private const string DayKey = "openalexbudgetday";

        private static readonly object Lock = new ();
        private static OpenAlexBudgetStatus _current = new ();
        private static BudgetDay _day;

        private readonly IConfigFileProvider _configFileProvider;
        private readonly IConfigRepository _configRepository;
        private readonly IEventAggregator _eventAggregator;

        public OpenAlexBudget(IConfigFileProvider configFileProvider, IConfigRepository configRepository, IEventAggregator eventAggregator)
        {
            _configFileProvider = configFileProvider;
            _configRepository = configRepository;
            _eventAggregator = eventAggregator;
        }

        public OpenAlexBudgetStatus Current
        {
            get
            {
                lock (Lock)
                {
                    var day = Day();
                    var current = _current.Copy();
                    current.PrepaidSpentTodayUsd = day.PrepaidSpent;
                    current.CachedPdfsToday = day.CachedPdfs;
                    current.PrepaidCapUsd = _configFileProvider.OpenAlexPrepaidCapUsd;

                    return current;
                }
            }
        }

        public bool CachedPdfsStopped
        {
            get
            {
                var spendable = Spendable();

                return spendable.HasValue && spendable.Value - CachedPdfUsd < ReserveUsd;
            }
        }

        public bool MetadataPaused
        {
            get
            {
                lock (Lock)
                {
                    var free = Fresh()?.RemainingUsd;

                    return free.HasValue && free.Value < MetadataFloorUsd && PrepaidAllowed() < MetadataFloorUsd;
                }
            }
        }

        public void Update(HttpHeader headers)
        {
            var remaining = Int(headers, "x-ratelimit-remaining");

            if (remaining == null)
            {
                return;
            }

            var reset = Int(headers, "x-ratelimit-reset");
            var now = DateTime.UtcNow;
            var prepaid = Decimal(headers, "x-ratelimit-prepaid-remaining-usd");

            Change(() =>
            {
                _current = new OpenAlexBudgetStatus
                {
                    Limit = Int(headers, "x-ratelimit-limit"),
                    Remaining = remaining,
                    LimitUsd = Decimal(headers, "x-ratelimit-limit-usd"),
                    RemainingUsd = Decimal(headers, "x-ratelimit-remaining-usd"),
                    PrepaidRemainingUsd = prepaid,
                    ResetsAt = reset.HasValue ? now.AddSeconds(reset.Value) : null,
                    UpdatedAt = now
                };

                var day = Day();
                var resetsAt = _current.ResetsAt;

                // A new budget day: the reset time moved on by hours, not by clock drift
                if (resetsAt.HasValue && (day.ResetsAt == null || resetsAt.Value > day.ResetsAt.Value.AddHours(1)))
                {
                    day = new BudgetDay { ResetsAt = resetsAt, LastPrepaid = day.LastPrepaid };
                }

                // Credit going down is spending; going up is a purchase, which isn't
                if (prepaid.HasValue && day.LastPrepaid.HasValue && prepaid.Value < day.LastPrepaid.Value)
                {
                    day.PrepaidSpent += day.LastPrepaid.Value - prepaid.Value;
                }

                day.LastPrepaid = prepaid ?? day.LastPrepaid;

                return day;
            });
        }

        public void RecordCachedPdf()
        {
            Change(() =>
            {
                var day = Day();
                day.CachedPdfs++;

                if (_current.RemainingUsd >= CachedPdfUsd)
                {
                    _current.RemainingUsd -= CachedPdfUsd;
                }
                else if (_current.RemainingUsd.HasValue)
                {
                    // Paid from prepaid credit; the next report shows it gone, so count it now
                    day.PrepaidSpent += CachedPdfUsd;
                    day.LastPrepaid -= CachedPdfUsd;
                    _current.PrepaidRemainingUsd -= CachedPdfUsd;
                }

                return day;
            });
        }

        // For tests
        public static void Reset()
        {
            lock (Lock)
            {
                _current = new OpenAlexBudgetStatus();
                _day = null;
            }
        }

        // Free budget left plus prepaid credit within today's cap; null when unknown
        private decimal? Spendable()
        {
            lock (Lock)
            {
                var free = Fresh()?.RemainingUsd;

                return free.HasValue ? free.Value + PrepaidAllowed() : null;
            }
        }

        private decimal PrepaidAllowed()
        {
            var capLeft = Math.Max(0, _configFileProvider.OpenAlexPrepaidCapUsd - Day().PrepaidSpent);

            return Math.Min(_current.PrepaidRemainingUsd ?? 0, capLeft);
        }

        // The latest figures, unless the budget has reset since
        private static OpenAlexBudgetStatus Fresh()
        {
            return _current.ResetsAt.HasValue && _current.ResetsAt.Value > DateTime.UtcNow ? _current : null;
        }

        private void Change(Func<BudgetDay> change)
        {
            bool before;
            bool after;

            lock (Lock)
            {
                before = CachedPdfsStopped || MetadataPaused;
                var old = JsonSerializer.Serialize(Day());
                _day = change();
                var updated = JsonSerializer.Serialize(_day);

                if (updated != old)
                {
                    _configRepository.Upsert(DayKey, updated);
                }

                after = CachedPdfsStopped || MetadataPaused;
            }

            if (before != after)
            {
                _eventAggregator.PublishEvent(new OpenAlexBudgetChangedEvent());
            }
        }

        private BudgetDay Day()
        {
            if (_day == null)
            {
                try
                {
                    var stored = _configRepository.Get(DayKey)?.Value;
                    _day = stored == null ? new BudgetDay() : JsonSerializer.Deserialize<BudgetDay>(stored);
                }
                catch (JsonException)
                {
                    _day = new BudgetDay();
                }
            }

            // A stored day that has reset no longer counts
            if (_day.ResetsAt.HasValue && _day.ResetsAt.Value <= DateTime.UtcNow)
            {
                _day = new BudgetDay { LastPrepaid = _day.LastPrepaid };
            }

            return _day;
        }

        private static int? Int(HttpHeader headers, string name)
        {
            return int.TryParse(headers?.GetSingleValue(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value >= 0 ? value : null;
        }

        private static decimal? Decimal(HttpHeader headers, string name)
        {
            return decimal.TryParse(headers?.GetSingleValue(name), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value >= 0 ? value : null;
        }

        private class BudgetDay
        {
            public DateTime? ResetsAt { get; set; }
            public decimal? LastPrepaid { get; set; }
            public decimal PrepaidSpent { get; set; }
            public int CachedPdfs { get; set; }
        }
    }
}
