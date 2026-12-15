using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Pmc;

namespace NzbDrone.Core.Download.Clients.Direct
{
    public class WileyRequest
    {
        public string Url { get; set; }

        // Sent only to Host, never after a redirect to another host
        public Dictionary<string, string> Headers { get; set; }
    }

    public interface IWileyTdm
    {
        // The Wiley TDM API request for the work's published PDF, or null when there is no token,
        // the work's DOI isn't Wiley's, or the release is another version
        WileyRequest Find(string foreignBookId, string releaseTitle);
    }

    // Wiley's text-and-data-mining API (#80) serves a work's published PDF to anyone with a free
    // token (Settings > Metadata) who has accepted Wiley's TDM terms: open-access papers always,
    // others only from a network entitled to them. Direct tries it when a copy's own link fails,
    // before the paid OpenAlex cached copy. At most one request every 10 seconds, one at a time.
    public class WileyTdm : IWileyTdm
    {
        public const string Host = "api.wiley.com";
        public const string ApiUrl = "https://api.wiley.com/onlinelibrary/tdm/v1/articles/";
        public const string TokenHeader = "Wiley-TDM-Client-Token";

        public static readonly ProviderLimits Limits = new ("Wiley", TimeSpan.FromSeconds(10), 1);

        // DOI prefixes Wiley publishes under (Wiley, Wiley-Blackwell, Blackwell, The Physiological Society)
        public static readonly string[] Prefixes = { "10.1002/", "10.1111/", "10.1113/", "10.1046/", "10.1034/" };

        private readonly IConfigFileProvider _configFileProvider;
        private readonly IBookService _bookService;
        private readonly Logger _logger;

        public WileyTdm(IConfigFileProvider configFileProvider, IBookService bookService, Logger logger)
        {
            _configFileProvider = configFileProvider;
            _bookService = bookService;
            _logger = logger;
        }

        public WileyRequest Find(string foreignBookId, string releaseTitle)
        {
            var token = _configFileProvider.WileyTdmToken;

            if (token.IsNullOrWhiteSpace() || foreignBookId.IsNullOrWhiteSpace())
            {
                return null;
            }

            var doi = Doi(_bookService.FindById(foreignBookId)?.Doi);

            if (doi == null || !IsWiley(doi))
            {
                return null;
            }

            // The API serves the published version only
            var version = PmcCloud.Version(releaseTitle);

            if (version != null && version != VersionType.Published)
            {
                _logger.Debug("Not asking Wiley for {0}: Wiley's API serves only the published version", releaseTitle);
                return null;
            }

            return new WileyRequest
            {
                Url = ApiUrl + Uri.EscapeDataString(doi),
                Headers = new Dictionary<string, string> { { TokenHeader, token.Trim() } }
            };
        }

        public static bool IsWiley(string doi)
        {
            return Prefixes.Any(p => doi.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }

        // A bare DOI from a stored one, which may be a doi.org link
        public static string Doi(string stored)
        {
            if (stored.IsNullOrWhiteSpace())
            {
                return null;
            }

            var doi = stored.Trim();

            foreach (var prefix in new[] { "https://doi.org/", "http://doi.org/", "https://dx.doi.org/", "http://dx.doi.org/", "doi:" })
            {
                if (doi.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    doi = doi.Substring(prefix.Length);
                    break;
                }
            }

            return doi.StartsWith("10.", StringComparison.Ordinal) ? doi : null;
        }
    }
}
