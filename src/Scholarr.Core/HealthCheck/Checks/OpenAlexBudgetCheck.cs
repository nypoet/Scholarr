using Scholarr.Common.Extensions;
using Scholarr.Core.Configuration;
using Scholarr.Core.Localization;
using Scholarr.Core.MetadataSource.OpenAlex;

namespace Scholarr.Core.HealthCheck.Checks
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
                return new HealthCheck(GetType(), HealthCheckResult.Warning, string.Format(_localizationService.GetLocalizedString("OpenAlexBudgetMetadataPausedHealthCheck"), resets), "#openalex-requests-are-paused");
            }

            if (_budget.CachedPdfsStopped)
            {
                return new HealthCheck(GetType(), HealthCheckResult.Warning, string.Format(_localizationService.GetLocalizedString("OpenAlexBudgetCachedPdfsStoppedHealthCheck"), resets), "#cached-pdfs-are-stopped");
            }

            return new HealthCheck(GetType());
        }
    }
}
