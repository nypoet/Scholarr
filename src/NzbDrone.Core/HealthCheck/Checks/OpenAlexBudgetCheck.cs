using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.OpenAlex;

namespace NzbDrone.Core.HealthCheck.Checks
{
    // Warns when OpenAlex's budget stops cached PDFs or pauses metadata until it resets (#79)
    [CheckOn(typeof(OpenAlexBudgetChangedEvent))]
    public class OpenAlexBudgetCheck : HealthCheckBase
    {
        private readonly IOpenAlexBudget _budget;
        private readonly IConfigFileProvider _configFileProvider;

        public OpenAlexBudgetCheck(IOpenAlexBudget budget, IConfigFileProvider configFileProvider, ILocalizationService localizationService)
            : base(localizationService)
        {
            _budget = budget;
            _configFileProvider = configFileProvider;
        }

        public override HealthCheck Check()
        {
            if (_configFileProvider.OpenAlexApiKey.IsNullOrWhiteSpace())
            {
                return new HealthCheck(GetType());
            }

            var resets = _budget.Current.ResetsAt?.ToLocalTime().ToString("t") ?? "?";

            if (_budget.MetadataPaused)
            {
                return new HealthCheck(GetType(), HealthCheckResult.Warning, string.Format(_localizationService.GetLocalizedString("OpenAlexBudgetMetadataPausedHealthCheck"), resets));
            }

            if (_budget.CachedPdfsStopped)
            {
                return new HealthCheck(GetType(), HealthCheckResult.Warning, string.Format(_localizationService.GetLocalizedString("OpenAlexBudgetCachedPdfsStoppedHealthCheck"), resets));
            }

            return new HealthCheck(GetType());
        }
    }
}
