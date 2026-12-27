using System.Linq;
using Scholarr.Core.Indexers.Newznab;

namespace Scholarr.Core.Indexers.Torznab
{
    public class TorznabRequestGenerator : NewznabRequestGenerator
    {
        public TorznabRequestGenerator(INewznabCapabilitiesProvider capabilitiesProvider)
        : base(capabilitiesProvider)
        {
        }

        protected override bool SupportsWorkSearch
        {
            get
            {
                var capabilities = _capabilitiesProvider.GetCapabilities(Settings);

                return capabilities.SupportedWorkSearchParameters != null &&
                       capabilities.SupportedWorkSearchParameters.Contains("q") &&
                       capabilities.SupportedWorkSearchParameters.Contains("author") &&
                       capabilities.SupportedWorkSearchParameters.Contains("title");
            }
        }
    }
}
