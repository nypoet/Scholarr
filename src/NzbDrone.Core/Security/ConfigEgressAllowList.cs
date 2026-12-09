using System.Collections.Generic;
using NzbDrone.Common.Http.Egress;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Security
{
    // The allowed private ranges setting (Settings -> General -> Security), for the safe downloader
    public class ConfigEgressAllowList : IEgressAllowList
    {
        private readonly IConfigService _configService;
        private string _text;
        private List<AddressRange> _ranges = new ();

        public ConfigEgressAllowList(IConfigService configService)
        {
            _configService = configService;
        }

        public IReadOnlyList<AddressRange> AllowedRanges
        {
            get
            {
                var text = _configService.AllowedPrivateRanges;

                if (text != _text)
                {
                    _ranges = EgressPolicy.ParseAllowedRanges(text);
                    _text = text;
                }

                return _ranges;
            }
        }
    }
}
