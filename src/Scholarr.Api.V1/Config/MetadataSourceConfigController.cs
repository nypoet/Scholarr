using System.Collections.Generic;
using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Http.REST.Attributes;
using Scholarr.Http;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Config
{
    // Settings for the metadata providers (OpenAlex key, Wiley TDM token (#80), contact email for the User-Agent and
    // Crossref's polite pool), OpenAlex's daily budget and the prepaid credit cap (#79). They live in config.xml.
    [V1ApiController("config/metadatasource")]
    public class MetadataSourceConfigController : RestController<MetadataSourceConfigResource>
    {
        // Sent instead of the key; sending it back leaves the key unchanged
        public const string HiddenKey = "********";

        private readonly IConfigFileProvider _configFileProvider;
        private readonly IOpenAlexBudget _budget;

        public MetadataSourceConfigController(IConfigFileProvider configFileProvider, IOpenAlexBudget budget)
        {
            _configFileProvider = configFileProvider;
            _budget = budget;

            SharedValidator.RuleFor(c => c.MetadataContactEmail).EmailAddress().When(c => c.MetadataContactEmail.IsNotNullOrWhiteSpace());
            SharedValidator.RuleFor(c => c.OpenAlexPrepaidCapUsd).InclusiveBetween(0, 1000);
            SharedValidator.RuleFor(c => c.OpenAlexApiKey).Matches(@"^[^\s<>&]*$").WithMessage("The key cannot contain spaces or < > &");
            SharedValidator.RuleFor(c => c.WileyTdmToken).Matches(@"^[^\s<>&]*$").WithMessage("The token cannot contain spaces or < > &");
        }

        protected override MetadataSourceConfigResource GetResourceById(int id)
        {
            return GetMetadataSourceConfig();
        }

        [HttpGet]
        public MetadataSourceConfigResource GetMetadataSourceConfig()
        {
            return new MetadataSourceConfigResource
            {
                Id = 1,
                OpenAlexApiKey = _configFileProvider.OpenAlexApiKey.IsNotNullOrWhiteSpace() ? HiddenKey : string.Empty,
                MetadataContactEmail = _configFileProvider.MetadataContactEmail,
                WileyTdmToken = _configFileProvider.WileyTdmToken.IsNotNullOrWhiteSpace() ? HiddenKey : string.Empty,
                WileyTdmClosedAccess = _configFileProvider.WileyTdmClosedAccess,
                OpenAlexPrepaidCapUsd = _configFileProvider.OpenAlexPrepaidCapUsd,
                OpenAlexBudget = _budget.Current
            };
        }

        [RestPutById]
        public ActionResult<MetadataSourceConfigResource> SaveMetadataSourceConfig(MetadataSourceConfigResource resource)
        {
            var values = new Dictionary<string, object>
            {
                { nameof(IConfigFileProvider.MetadataContactEmail), resource.MetadataContactEmail?.Trim() ?? string.Empty },
                { nameof(IConfigFileProvider.OpenAlexPrepaidCapUsd), resource.OpenAlexPrepaidCapUsd.ToString(CultureInfo.InvariantCulture) },
                { nameof(IConfigFileProvider.WileyTdmClosedAccess), resource.WileyTdmClosedAccess }
            };

            if (resource.OpenAlexApiKey != HiddenKey)
            {
                values.Add(nameof(IConfigFileProvider.OpenAlexApiKey), resource.OpenAlexApiKey?.Trim() ?? string.Empty);
            }

            if (resource.WileyTdmToken != HiddenKey)
            {
                values.Add(nameof(IConfigFileProvider.WileyTdmToken), resource.WileyTdmToken?.Trim() ?? string.Empty);
            }

            _configFileProvider.SaveConfigDictionary(values);

            return Accepted(resource.Id);
        }
    }
}
