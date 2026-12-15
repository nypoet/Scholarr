using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.MetadataSource.Pmc;

namespace NzbDrone.Core.MetadataSource.Crossref
{
    public interface ICrossrefTextMining
    {
        // The work's keyless text-mining PDF link for the release's version, or null
        string FindPdf(string foreignBookId, string releaseTitle, string failedUrl);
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
        private readonly IBookService _bookService;
        private readonly IEditionService _editionService;
        private readonly Logger _logger;

        public CrossrefTextMining(ICrossrefProxy crossref, IBookService bookService, IEditionService editionService, Logger logger)
        {
            _crossref = crossref;
            _bookService = bookService;
            _editionService = editionService;
            _logger = logger;
        }

        public string FindPdf(string foreignBookId, string releaseTitle, string failedUrl)
        {
            var book = foreignBookId == null ? null : _bookService.FindById(foreignBookId);

            if (book?.Doi.IsNullOrWhiteSpace() != false)
            {
                return null;
            }

            var version = PmcCloud.Version(releaseTitle);

            if (!_editionService.GetEditionsByBook(book.Id).Any(e => e.IsOpenAccess && (version == null || e.VersionType == version)))
            {
                _logger.Debug("Not trying Crossref's links for {0}: no open copy of that version", releaseTitle);
                return null;
            }

            CrossrefWorkResource work;

            try
            {
                work = _crossref.GetWork(book.Doi);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Couldn't get Crossref's links for {0}", releaseTitle);
                return null;
            }

            return work?.Link?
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
