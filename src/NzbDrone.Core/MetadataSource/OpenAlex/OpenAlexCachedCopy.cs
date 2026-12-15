using System;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MetadataSource.OpenAlex
{
    public class CachedCopy
    {
        public string Url { get; set; }

        // Why there is no usable cached copy, when Url is null
        public string Reason { get; set; }
    }

    public interface IOpenAlexCachedCopy
    {
        CachedCopy Find(string foreignBookId, string releaseTitle);

        // A cached PDF was downloaded: counts against today's budget (#79)
        void Downloaded();
    }

    // OpenAlex's own cached PDF of an open-access work (#69), for when a copy's link refuses
    // Scholarr. A download costs $0.01 of the daily budget (a free key gets $1 a day); the work
    // lookup before it is free. The content API doesn't say which version it serves, so the
    // cached copy is used only when the work's best open copy is the same version as the release.
    public class OpenAlexCachedCopy : IOpenAlexCachedCopy
    {
        public const string ContentUrl = "https://content.openalex.org/works";

        private readonly IOpenAlexProxy _proxy;
        private readonly IOpenAlexBudget _budget;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly Logger _logger;

        public OpenAlexCachedCopy(IOpenAlexProxy proxy, IOpenAlexBudget budget, IConfigFileProvider configFileProvider, Logger logger)
        {
            _proxy = proxy;
            _budget = budget;
            _configFileProvider = configFileProvider;
            _logger = logger;
        }

        public CachedCopy Find(string foreignBookId, string releaseTitle)
        {
            var key = _configFileProvider.OpenAlexApiKey;
            var id = OpenAlexProxy.ShortId(foreignBookId);
            var version = OpenAlexVersion(QualityParser.ParseQuality(releaseTitle ?? string.Empty).Quality);

            if (key.IsNullOrWhiteSpace())
            {
                return None("no OpenAlex API key is configured");
            }

            if (id.IsNullOrWhiteSpace() || !id.StartsWith("W", StringComparison.Ordinal))
            {
                return None("the work has no OpenAlex ID");
            }

            if (version == null)
            {
                return None("the copy's version is unknown");
            }

            if (BudgetTooLow())
            {
                return None("less than $0.25 of today's OpenAlex budget would be left");
            }

            WorkResource work;

            try
            {
                work = _proxy.GetWork(id);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Could not look up {0} on OpenAlex", id);
                return None("OpenAlex could not be reached");
            }

            if (work == null)
            {
                return None("OpenAlex does not know the work");
            }

            if (work.OpenAccess?.IsOa != true)
            {
                return None("OpenAlex does not mark the work as open access");
            }

            if (work.HasContent?.Pdf != true)
            {
                return None("OpenAlex has no cached PDF of the work");
            }

            if (work.BestOaLocation?.Version != version)
            {
                return None("OpenAlex's cached PDF may be another version");
            }

            // The lookup brought a fresh budget report
            if (BudgetTooLow())
            {
                return None("less than $0.25 of today's OpenAlex budget would be left");
            }

            return new CachedCopy { Url = $"{ContentUrl}/{id}.pdf?api_key={Uri.EscapeDataString(key)}" };
        }

        // OpenAlex's name for a PDF quality's version; null for a PDF of unknown version
        public static string OpenAlexVersion(Quality quality)
        {
            if (quality == Quality.PreprintPDF)
            {
                return "submittedVersion";
            }

            if (quality == Quality.AcceptedPDF)
            {
                return "acceptedVersion";
            }

            return quality == Quality.PublishedPDF ? "publishedVersion" : null;
        }

        public void Downloaded()
        {
            _budget.RecordCachedPdf();
        }

        // Keeps $0.25 of what Scholarr may spend today for metadata (#79)
        private bool BudgetTooLow()
        {
            return _budget.CachedPdfsStopped;
        }

        private static CachedCopy None(string reason)
        {
            return new CachedCopy { Reason = reason };
        }
    }
}
