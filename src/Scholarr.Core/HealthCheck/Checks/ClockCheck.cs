using System;
using Scholarr.Core.Localization;

namespace Scholarr.Core.HealthCheck.Checks
{
    [CheckOn(typeof(ClockChangedEvent))]
    public class ClockCheck : HealthCheckBase
    {
        private readonly IClockReader _clockReader;

        public ClockCheck(IClockReader clockReader, ILocalizationService localizationService)
            : base(localizationService)
        {
            _clockReader = clockReader;
        }

        public override HealthCheck Check()
        {
            var offset = _clockReader.Offset;

            if (offset == TimeSpan.Zero)
            {
                return new HealthCheck(GetType());
            }

            var message = _localizationService.GetLocalizedString(offset > TimeSpan.Zero ? "ClockAheadHealthCheck" : "ClockBehindHealthCheck");

            return new HealthCheck(GetType(), HealthCheckResult.Warning, string.Format(message, Describe(offset.Duration())), "#server-clock-is-wrong");
        }

        private static string Describe(TimeSpan time)
        {
            return time.TotalHours < 2 ? $"{time.TotalMinutes:0} minutes" :
                time.TotalDays < 2 ? $"{time.TotalHours:0} hours" :
                $"{time.TotalDays:0} days";
        }
    }
}
