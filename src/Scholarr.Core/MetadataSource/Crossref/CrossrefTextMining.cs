using System;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.Pmc;

namespace Scholarr.Core.MetadataSource.Crossref
{
    public interface ICrossrefTextMining
    {
        // The work's keyless text-mining PDF link for the release's version, or null
        string FindPdf(string foreignWorkId, string releaseTitle, string failedUrl);
    }

    // Publishers list full-text links on their Crossref records (#78). Links offered for text mining
    // sometimes live on a site without a bot wall: EAI's journal site serves EUDL papers that
    // eudl.eu hides behind a Cloudflare challenge. Direct tries one when a copy's own link fails.
    // Only text-mining links are used (similarity-checking links are given to Crossref for its
    // plagiarism checks, not offered for downloading), only PDFs, only of the failed copy's
    // version, and only for a work with an open copy of that version: Scholarr fetches nothing that
    // isn't open. Links that need a publisher key wait for #80.
    public class CrossrefTextMining : ICrossrefTextMining
    {
        // Hosts whose text-mining links need a key
        private static readonly string[] KeyedHosts = { "onlinelibrary.wiley.com", "api.wiley.com", "api.elsevier.com" };

        private readonly ICrossrefProxy _crossref;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly Logger _logger;

        public CrossrefTextMining(ICrossrefProxy crossref, IWorkService workService, IWorkVersionService workVersionService, Logger logger)
        {
            _crossref = crossref;
            _workService = workService;
            _workVersionService = workVersionService;
            _logger = logger;
        }

        public string FindPdf(string foreignWorkId, string releaseTitle, string failedUrl)
        {
            var work = foreignWorkId == null ? null : _workService.FindById(foreignWorkId);

            if (work?.Doi.IsNullOrWhiteSpace() != false)
            {
                return null;
            }

            var version = PmcCloud.Version(releaseTitle);

            if (!_workVersionService.GetWorkVersionsByWork(work.Id).Any(e => e.IsOpenAccess && (version == null || e.VersionType == version)))
            {
                _logger.Debug("Not trying Crossref's links for {0}: no open copy of that version", releaseTitle);
                return null;
            }

            CrossrefWorkResource record;

            try
            {
                record = _crossref.GetWork(work.Doi);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Couldn't get Crossref's links for {0}", releaseTitle);
                return null;
            }

            return record?.Link?
                .Where(l => l.IntendedApplication == "text-mining" &&
                            l.ContentType == "application/pdf" &&
                            Fits(l.ContentVersion, version) &&
                            Uri.TryCreate(l.Url?.Trim(), UriKind.Absolute, out var uri) &&
                            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
                            !KeyedHosts.Contains(uri.Host.ToLowerInvariant()) &&
                            !SameLink(uri, failedUrl))
                .Select(l => l.Url.Trim())
                .FirstOrDefault();
        }

        private static bool Fits(string contentVersion, VersionType? version)
        {
            return version switch
            {
                VersionType.Published => contentVersion == "vor",
                VersionType.Accepted => contentVersion == "am",
                VersionType.Preprint => false,
                _ => true
            };
        }

        // Ignoring http/https: the failed link was already tried over https
        private static bool SameLink(Uri link, string failedUrl)
        {
            return Uri.TryCreate(failedUrl, UriKind.Absolute, out var failed) &&
                   string.Equals(link.Host + link.PathAndQuery, failed.Host + failed.PathAndQuery, StringComparison.OrdinalIgnoreCase);
        }
    }
}
