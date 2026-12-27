using NzbDrone.Core.MetadataSource.OpenAlex;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Config
{
    public class MetadataSourceConfigResource : RestResource
    {
        // Never sent back: "********" when a key is set
        public string OpenAlexApiKey { get; set; }
        public string MetadataContactEmail { get; set; }
        public string WileyTdmToken { get; set; }
        public bool WileyTdmClosedAccess { get; set; }

        // Dollars of bought credit a day (#79)
        public decimal OpenAlexPrepaidCapUsd { get; set; }

        // Read only: OpenAlex's daily budget as of its last response
        public OpenAlexBudgetStatus OpenAlexBudget { get; set; }
    }
}
