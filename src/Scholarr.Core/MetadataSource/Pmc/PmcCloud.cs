using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using NLog;
using Scholarr.Common.Http.Egress;
using Scholarr.Core.Books;
using Scholarr.Core.Parser;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.MetadataSource.Pmc
{
    public class PmcPdf
    {
        public string Url { get; set; }

        // The MD5 PMC lists for the PDF, lower-case hex
        public string Md5 { get; set; }
    }

    public interface IPmcCloud
    {
        // The PMC ID of another open copy of the work, of the release's version, or null
        string FindPmcId(string foreignWorkId, string releaseTitle);

        // The PDF of the newest version of a PMC article; throws with the reason when there is none
        // that fits the release
        Task<PmcPdf> FindPdfAsync(string pmcId, string releaseTitle, CancellationToken token);
    }

    // PMC copies come from NIH's PMC Cloud Service on AWS (#75). The PMC website answers automated
    // downloads with a reCAPTCHA page, and NIH names the cloud service as one of the few allowed for
    // automated retrieval. It is free and needs no login. Each article version has a folder,
    // PMC123.1/, holding a JSON record that gives the PDF's location and MD5 and says whether the
    // copy is an author manuscript (Scholarr's Accepted version).
    public class PmcCloud : IPmcCloud
    {
        public const string Bucket = "https://pmc-oa-opendata.s3.amazonaws.com";
        private const long MaxRecordBytes = 1024 * 1024;

        private static readonly Regex PmcLink = new (@"^https?://(?:www\.|pmc\.)?(?:ncbi\.nlm\.nih\.gov/(?:pmc/)?articles|europepmc\.org/articles?)/(PMC\d+)(?:[/?#]|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly XNamespace S3 = "http://s3.amazonaws.com/doc/2006-03-01/";

        private readonly ISafeHttpClient _safeHttpClient;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly Logger _logger;

        public PmcCloud(ISafeHttpClient safeHttpClient, IWorkService workService, IWorkVersionService workVersionService, Logger logger)
        {
            _safeHttpClient = safeHttpClient;
            _workService = workService;
            _workVersionService = workVersionService;
            _logger = logger;
        }

        // "PMC5677002" from a PMC or Europe PMC article link, or null
        public static string PmcId(string url)
        {
            var match = url == null ? null : PmcLink.Match(url);

            return match?.Success == true ? match.Groups[1].Value.ToUpperInvariant() : null;
        }

        public string FindPmcId(string foreignWorkId, string releaseTitle)
        {
            var work = foreignWorkId == null ? null : _workService.FindById(foreignWorkId);

            if (work == null)
            {
                return null;
            }

            var version = Version(releaseTitle);

            return _workVersionService.GetWorkVersionsByWork(work.Id)
                .Where(e => e.IsOpenAccess && (version == null || e.VersionType == version))
                .Select(e => PmcId(e.PdfUrl) ?? e.Links?.Select(l => PmcId(l.Url)).FirstOrDefault(id => id != null))
                .FirstOrDefault(id => id != null);
        }

        public async Task<PmcPdf> FindPdfAsync(string pmcId, string releaseTitle, CancellationToken token)
        {
            var listing = XDocument.Parse(await GetTextAsync($"{Bucket}/?list-type=2&prefix={pmcId}.&delimiter=/", token));
            var newest = listing.Descendants(S3 + "Prefix")
                .Select(p => p.Value.TrimEnd('/'))
                .Select(p => int.TryParse(p.Substring(p.LastIndexOf('.') + 1), out var n) && p.StartsWith(pmcId + ".", StringComparison.Ordinal) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            if (newest == 0)
            {
                throw Refuse($"PMC's cloud service has no copy of {pmcId}");
            }

            var folder = $"{pmcId}.{newest}";

            using var record = JsonDocument.Parse(await GetTextAsync($"{Bucket}/{folder}/{folder}.json", token));
            var root = record.RootElement;
            var pdfUrl = root.TryGetProperty("pdf_url", out var pdf) && pdf.ValueKind == JsonValueKind.String ? pdf.GetString() : null;
            var manuscript = root.TryGetProperty("is_manuscript", out var m) && m.ValueKind == JsonValueKind.True;

            var match = pdfUrl == null ? null : Regex.Match(pdfUrl, @"^s3://pmc-oa-opendata/([^?]+\.pdf)\?md5=([0-9a-f]{32})$", RegexOptions.IgnoreCase);

            if (match?.Success != true)
            {
                throw Refuse($"PMC's cloud service has no PDF of {pmcId}");
            }

            // Import labels the file with the release's version, so PMC's copy must be that version
            var wanted = Version(releaseTitle);
            var offered = manuscript ? VersionType.Accepted : VersionType.Published;

            if (wanted != null && wanted != offered)
            {
                throw Refuse($"PMC's copy of {pmcId} is the {(manuscript ? "accepted manuscript" : "published version")}, not the release's version");
            }

            _logger.Debug("Found {0} in PMC's cloud service", folder);

            return new PmcPdf { Url = $"{Bucket}/{match.Groups[1].Value}", Md5 = match.Groups[2].Value.ToLowerInvariant() };
        }

        // The version a release title names (#52), or null
        public static VersionType? Version(string releaseTitle)
        {
            var quality = QualityParser.ParseQuality(releaseTitle ?? string.Empty).Quality;

            if (quality == Quality.PreprintPDF)
            {
                return VersionType.Preprint;
            }

            if (quality == Quality.AcceptedPDF)
            {
                return VersionType.Accepted;
            }

            return quality == Quality.PublishedPDF ? VersionType.Published : null;
        }

        private async Task<string> GetTextAsync(string url, CancellationToken token)
        {
            using var stream = new MemoryStream();
            await _safeHttpClient.DownloadAsync(url, stream, MaxRecordBytes, token);

            return System.Text.Encoding.UTF8.GetString(stream.ToArray());
        }

        private static SafeDownloadException Refuse(string reason)
        {
            return new SafeDownloadException(null, reason, false);
        }
    }
}
