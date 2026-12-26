using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Http.Egress;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Arxiv;
using NzbDrone.Core.MetadataSource.Crossref;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.MetadataSource.Pmc;

namespace NzbDrone.Core.Download.Clients.Direct
{
    public class DirectDownload
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Url { get; set; }
        public string ForeignBookId { get; set; }

        // Try OpenAlex's cached copy when this copy's link fails (#69)
        public bool UseCachedCopy { get; set; }

        // Allow plain http links and redirects to http (#76); off, an http link is tried over https
        public bool AllowHttp { get; set; }

        // Fetch MDPI copies from MDPI's file server (#77); null when the setting is off
        public MdpiSource Mdpi { get; set; }

        // Try the work's Crossref text-mining link when this copy's link fails (#78)
        public bool UseCrossrefLinks { get; set; }
        public string Folder { get; set; }
        public DownloadItemStatus Status { get; set; }
        public string Message { get; set; }
        public long Size { get; set; }
    }

    public interface IDirectDownloadService
    {
        string Enqueue(string root, string title, string url, string foreignBookId, bool useCachedCopy = false, bool allowHttp = false, MdpiSource mdpi = null, bool useCrossrefLinks = false);
        List<DirectDownload> GetItems(string root);
        void Remove(string root, string id);
    }

    // Runs the Direct client's downloads (#64). Each download has its own folder under the
    // client's download folder, named by its ID, holding download.json (what to fetch), the PDF
    // once finished, or failed.txt with the reason. The queue is read back from those folders, so
    // finished files survive a restart and get imported, and a download a restart cut off starts
    // again. Files come only through the safe downloader, which refuses non-public addresses.
    //
    // Politeness: arxiv.org shares the arXiv metadata limit (one connection, a request every
    // 3 seconds); any other host gets one download at a time; at most two run at once in total.
    // A 429 or 503 is retried after Retry-After or a backoff with jitter, a few times at most.
    //
    // MDPI copies are fetched from MDPI's file server (#77, MdpiFileServer guesses the link), at most
    // one request every 2 seconds across the app, when the client's setting is on.
    //
    // PMC links are fetched from NIH's PMC Cloud Service, never the PMC website (#75). When a copy's
    // own link fails, the work's open PMC copy of the same version is tried next, for free, then
    // Wiley's TDM API when a token is set and the work is Wiley's (#80, IWileyTdm; the token goes
    // only to api.wiley.com and is never stored with the download), then
    // the work's Crossref text-mining link (#78, ICrossrefTextMining picks it), and then OpenAlex's
    // cached copy (#69, IOpenAlexCachedCopy decides). Url stays the copy's link, so
    // the import still attaches the file to that copy; the cached copy's URL holds the API key and
    // is never stored.
    public class DirectDownloadService : IDirectDownloadService
    {
        public const string InfoFile = "download.json";
        public const string FailedFile = "failed.txt";
        public const string DoneFile = "done";
        public const string PartialExtension = ".partial";
        public const int MaxConcurrent = 2;
        public const int MaxAttempts = 3;
        public static readonly TimeSpan MaxRetryWait = TimeSpan.FromMinutes(2);

        private static readonly byte[] PdfMagic = Encoding.ASCII.GetBytes("%PDF-");

        private readonly ISafeHttpClient _safeHttpClient;
        private readonly IRateLimitService _rateLimitService;
        private readonly IConfigService _configService;
        private readonly IOpenAlexCachedCopy _cachedCopy;
        private readonly IPmcCloud _pmcCloud;
        private readonly ICrossrefTextMining _crossrefTextMining;
        private readonly IWileyTdm _wileyTdm;
        private readonly Logger _logger;

        private readonly ConcurrentDictionary<string, DirectDownload> _active = new ();
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _cancel = new ();
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _hosts = new ();
        private readonly SemaphoreSlim _total = new (MaxConcurrent);
        private readonly Random _jitter = new ();

        public DirectDownloadService(ISafeHttpClient safeHttpClient, IRateLimitService rateLimitService, IConfigService configService, IOpenAlexCachedCopy cachedCopy, IPmcCloud pmcCloud, ICrossrefTextMining crossrefTextMining, IWileyTdm wileyTdm, Logger logger)
        {
            _safeHttpClient = safeHttpClient;
            _configService = configService;
            _rateLimitService = rateLimitService;
            _cachedCopy = cachedCopy;
            _pmcCloud = pmcCloud;
            _crossrefTextMining = crossrefTextMining;
            _wileyTdm = wileyTdm;
            _logger = logger;
        }

        // For tests: how long to wait before retrying; the real one sleeps
        public Func<TimeSpan, CancellationToken, Task> Delay { get; set; } = Task.Delay;

        public string Enqueue(string root, string title, string url, string foreignBookId, bool useCachedCopy = false, bool allowHttp = false, MdpiSource mdpi = null, bool useCrossrefLinks = false)
        {
            SafeHttpClient.ParseLink(url);

            var download = new DirectDownload
            {
                Id = "direct-" + Guid.NewGuid().ToString("N"),
                Title = title,
                Url = url,
                ForeignBookId = foreignBookId,
                UseCachedCopy = useCachedCopy,
                AllowHttp = allowHttp,
                Mdpi = mdpi,
                UseCrossrefLinks = useCrossrefLinks
            };

            download.Folder = Path.Combine(root, download.Id);
            Directory.CreateDirectory(download.Folder);
            File.WriteAllText(Path.Combine(download.Folder, InfoFile), JsonSerializer.Serialize(download));

            Start(download);

            return download.Id;
        }

        public List<DirectDownload> GetItems(string root)
        {
            if (!Directory.Exists(root))
            {
                return new List<DirectDownload>();
            }

            var items = new List<DirectDownload>();

            foreach (var folder in Directory.GetDirectories(root, "direct-*"))
            {
                var item = Read(folder);

                if (item != null)
                {
                    items.Add(item);
                }
            }

            return items;
        }

        public void Remove(string root, string id)
        {
            if (_cancel.TryRemove(id, out var cancel))
            {
                cancel.Cancel();
            }

            _active.TryRemove(id, out _);

            var folder = Path.Combine(root, id);

            if (Path.GetFileName(folder) == id && id.StartsWith("direct-") && Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        private DirectDownload Read(string folder)
        {
            var id = Path.GetFileName(folder);

            if (_active.TryGetValue(id, out var active))
            {
                return active;
            }

            DirectDownload item;

            try
            {
                item = JsonSerializer.Deserialize<DirectDownload>(File.ReadAllText(Path.Combine(folder, InfoFile)));
            }
            catch (Exception ex) when (ex is IOException || ex is JsonException)
            {
                return null;
            }

            item.Id = id;
            item.Folder = folder;

            var failed = Path.Combine(folder, FailedFile);
            var pdf = Directory.GetFiles(folder, "*.pdf").FirstOrDefault();

            if (File.Exists(failed))
            {
                item.Status = DownloadItemStatus.Failed;
                item.Message = File.ReadAllText(failed);
            }
            else if (pdf != null)
            {
                item.Status = DownloadItemStatus.Completed;
                item.Size = new FileInfo(pdf).Length;
            }
            else if (File.Exists(Path.Combine(folder, DoneFile)))
            {
                // Finished and already imported (the PDF was moved out)
                item.Status = DownloadItemStatus.Completed;
            }
            else
            {
                // Cut off by a restart: start again
                _logger.Debug("Restarting the interrupted download {0}", item.Title);
                Start(item);
                return _active.GetValueOrDefault(id) ?? item;
            }

            return item;
        }

        private void Start(DirectDownload download)
        {
            download.Status = DownloadItemStatus.Queued;

            if (!_active.TryAdd(download.Id, download))
            {
                return;
            }

            var cancel = new CancellationTokenSource();
            _cancel[download.Id] = cancel;

            Task.Run(() => RunAsync(download, cancel.Token));
        }

        public static bool IsArxiv(string host)
        {
            return host.Equals("arxiv.org", StringComparison.OrdinalIgnoreCase) ||
                   host.EndsWith(".arxiv.org", StringComparison.OrdinalIgnoreCase);
        }

        private async Task RunAsync(DirectDownload download, CancellationToken token)
        {
            try
            {
                var host = new Uri(download.Url).Host.ToLowerInvariant();

                // An offer of a Wiley paper with no open copy (#84): only Wiley has it, so no fallback
                if (WileyTdm.IsApiLink(download.Url))
                {
                    await FetchWileyAsync(download, token);
                    return;
                }

                var pmcId = PmcCloud.PmcId(download.Url);
                var mdpiLinks = download.Mdpi == null ? new List<string>() : MdpiFileServer.Candidates(download.Url, download.Mdpi);

                try
                {
                    if (pmcId != null)
                    {
                        await FetchPmcAsync(download, pmcId, token);
                    }
                    else if (mdpiLinks.Any())
                    {
                        await FetchMdpiAsync(download, mdpiLinks, token);
                    }
                    else
                    {
                        await FetchLinkAsync(download, download.Url, token);
                    }
                }
                catch (Exception ex) when (!token.IsCancellationRequested && !IsArxiv(host))
                {
                    var reason = Reason(ex);
                    var otherPmcId = pmcId == null ? _pmcCloud.FindPmcId(download.ForeignBookId, download.Title) : null;

                    if (otherPmcId != null)
                    {
                        try
                        {
                            _logger.Info("{0}; trying PMC's copy of {1}", reason, download.Title);
                            await FetchPmcAsync(download, otherPmcId, token);
                            _logger.Info("Downloaded {0} from PMC ({1})", download.Title, reason);

                            return;
                        }
                        catch (Exception pmcEx) when (!token.IsCancellationRequested)
                        {
                            reason = $"{reason}; PMC's copy failed too: {Reason(pmcEx)}";
                        }
                    }

                    var wiley = _wileyTdm.Find(download.ForeignBookId, download.Title);

                    if (wiley != null)
                    {
                        try
                        {
                            _logger.Info("{0}; trying Wiley's TDM API for {1}", reason, download.Title);
                            await FetchFromAsync(download, wiley.Url, WileyTdm.Host, token, null, wiley.Headers);
                            _logger.Info("Downloaded {0} from Wiley's TDM API ({1})", download.Title, reason);

                            return;
                        }
                        catch (Exception wileyEx) when (!token.IsCancellationRequested)
                        {
                            reason = $"{reason}; Wiley's TDM API failed too: {WileyTdm.Refusal(wileyEx)}";
                        }
                    }

                    var crossrefLink = download.UseCrossrefLinks ? _crossrefTextMining.FindPdf(download.ForeignBookId, download.Title, download.Url) : null;

                    if (crossrefLink != null)
                    {
                        try
                        {
                            _logger.Info("{0}; trying Crossref's text-mining link for {1}", reason, download.Title);
                            await FetchLinkAsync(download, crossrefLink, token);
                            _logger.Info("Downloaded {0} from Crossref's text-mining link ({1})", download.Title, reason);

                            return;
                        }
                        catch (Exception crossrefEx) when (!token.IsCancellationRequested)
                        {
                            reason = $"{reason}; Crossref's link failed too: {Reason(crossrefEx)}";
                        }
                    }

                    if (!download.UseCachedCopy)
                    {
                        throw new SafeDownloadException(null, reason, false);
                    }

                    await FetchCachedCopyAsync(download, reason, token);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Fail(download, Reason(ex));
            }
            finally
            {
                _active.TryRemove(download.Id, out _);
                _cancel.TryRemove(download.Id, out _);
            }
        }

        // A link to fetch as it is. With plain http off, an http link is tried over https instead (#76)
        private async Task FetchLinkAsync(DirectDownload download, string url, CancellationToken token)
        {
            var uri = new Uri(url);
            var host = uri.Host.ToLowerInvariant();

            if (download.AllowHttp || uri.Scheme != Uri.UriSchemeHttp)
            {
                await FetchFromAsync(download, url, host, token);
                return;
            }

            try
            {
                await FetchFromAsync(download, new UriBuilder(uri) { Scheme = Uri.UriSchemeHttps, Port = -1 }.Uri.AbsoluteUri, host, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested && PlainHttpCouldHelp(ex))
            {
                _logger.Debug(ex, "{0} has no working https link for {1}", host, download.Title);
                throw new SafeDownloadException(host, $"{host} offers this link only over plain http", true) { IsPlainHttp = true };
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                // The host answered over https and refused for another reason; plain http would not help (#81)
                var safe = ex as SafeDownloadException;

                throw new SafeDownloadException(safe?.Host ?? host, $"{Reason(ex)} (tried over https because plain http is off)", safe?.IsRefused ?? false, ex)
                {
                    StatusCode = safe?.StatusCode,
                    RetryAfter = safe?.RetryAfter
                };
            }
        }

        // True when an https attempt failed in a way plain http could fix: a redirect back to http, no TLS
        // or a bad certificate, or nothing answering on the https port
        private static bool PlainHttpCouldHelp(Exception ex)
        {
            if (ex is SafeDownloadException { IsPlainHttp: true })
            {
                return true;
            }

            for (var inner = ex; inner != null; inner = inner.InnerException)
            {
                var couldHelp = inner is AuthenticationException or OperationCanceledException or TimeoutException ||
                                (inner is SocketException socket && socket.SocketErrorCode is SocketError.ConnectionRefused or SocketError.TimedOut or SocketError.ConnectionReset) ||
                                (inner is HttpRequestException && inner.InnerException is IOException);

                if (couldHelp)
                {
                    return true;
                }
            }

            return false;
        }

        private async Task FetchWileyAsync(DirectDownload download, CancellationToken token)
        {
            var headers = _wileyTdm.Headers() ?? throw new SafeDownloadException(WileyTdm.Host, "No Wiley TDM token is set in Settings > Metadata", false);

            try
            {
                await FetchFromAsync(download, download.Url, WileyTdm.Host, token, null, headers);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                throw new SafeDownloadException(WileyTdm.Host, WileyTdm.Refusal(ex), false);
            }
        }

        // Each guess at the journal's web name; a 404 means a wrong guess, anything else stops
        private async Task FetchMdpiAsync(DirectDownload download, List<string> links, CancellationToken token)
        {
            foreach (var link in links)
            {
                try
                {
                    await FetchFromAsync(download, link, MdpiFileServer.Host, token);
                    _logger.Debug("Downloaded {0} from MDPI's file server", download.Title);

                    return;
                }
                catch (SafeDownloadException ex) when (ex.StatusCode == 404)
                {
                    _logger.Debug("MDPI's file server has no {0}", link);
                }
            }

            throw new SafeDownloadException(MdpiFileServer.Host, $"MDPI's file server has no copy of {download.Title}", false);
        }

        private async Task FetchPmcAsync(DirectDownload download, string pmcId, CancellationToken token)
        {
            var pdf = await _pmcCloud.FindPdfAsync(pmcId, download.Title, token);

            await FetchFromAsync(download, pdf.Url, new Uri(pdf.Url).Host, token, pdf.Md5);
        }

        private async Task FetchCachedCopyAsync(DirectDownload download, string reason, CancellationToken token)
        {
            var cached = _cachedCopy.Find(download.ForeignBookId, download.Title);

            if (cached?.Url == null)
            {
                _logger.Debug("Not trying OpenAlex's cached copy of {0}: {1}", download.Title, cached?.Reason);
                throw new SafeDownloadException(null, reason, false);
            }

            _logger.Info("{0}; trying OpenAlex's cached copy of {1}", reason, download.Title);

            try
            {
                await _rateLimitService.WaitAndPulseAsync(OpenAlexProxy.Limits.Name, OpenAlexProxy.Limits.MinInterval);
                await FetchFromAsync(download, cached.Url, new Uri(cached.Url).Host, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                // The cached copy's URL holds the API key
                throw new SafeDownloadException(null, $"{reason}; OpenAlex's cached copy failed too: {CleanseLogMessage.Cleanse(Reason(ex))}", false);
            }

            _cachedCopy.Downloaded();
            _logger.Info("Downloaded {0} from OpenAlex's cached copy ({1})", download.Title, reason);
        }

        private static string Reason(Exception ex)
        {
            if (ex is SafeDownloadException { IsPlainHttp: true })
            {
                return $"{ex.Message} (allow plain http in the Direct client's settings)";
            }

            return ex is SafeDownloadException ? ex.Message : $"Download failed: {ex.Message}";
        }

        private async Task FetchFromAsync(DirectDownload download, string url, string host, CancellationToken token, string md5 = null, IReadOnlyDictionary<string, string> hostHeaders = null)
        {
            var hostSlot = IsArxiv(host) ?
                ProviderHttpClient.ConnectionSlot(ArxivProxy.Limits) :
                _hosts.GetOrAdd(host, _ => new SemaphoreSlim(1));

            await hostSlot.WaitAsync(token);

            try
            {
                await _total.WaitAsync(token);

                try
                {
                    await FetchAsync(download, url, host, token, md5, hostHeaders);
                }
                finally
                {
                    _total.Release();
                }
            }
            finally
            {
                hostSlot.Release();
            }
        }

        private async Task FetchAsync(DirectDownload download, string url, string host, CancellationToken token, string md5, IReadOnlyDictionary<string, string> hostHeaders)
        {
            var name = FileName(download.Title);
            var partial = Path.Combine(download.Folder, name + PartialExtension);

            for (var attempt = 1; ; attempt++)
            {
                if (IsArxiv(host))
                {
                    await _rateLimitService.WaitAndPulseAsync(ArxivProxy.Limits.Name, ArxivProxy.Limits.MinInterval);
                }
                else if (host == MdpiFileServer.Host)
                {
                    await _rateLimitService.WaitAndPulseAsync(MdpiFileServer.Limits.Name, MdpiFileServer.Limits.MinInterval);
                }
                else if (host == WileyTdm.Host)
                {
                    await _rateLimitService.WaitAndPulseAsync(WileyTdm.Limits.Name, WileyTdm.Limits.MinInterval);
                }

                download.Status = DownloadItemStatus.Downloading;

                try
                {
                    await using (var target = new FileStream(partial, FileMode.Create, FileAccess.Write))
                    {
                        // No bigger than import accepts (#65)
                        var http = download.AllowHttp ? HttpPolicy.Allow : HttpPolicy.Refuse;
                        var maxBytes = _configService.MaximumDocumentSize * 1024L * 1024L;

                        if (hostHeaders == null)
                        {
                            await _safeHttpClient.DownloadAsync(url, target, maxBytes, http, token);
                        }
                        else
                        {
                            await _safeHttpClient.DownloadAsync(url, target, maxBytes, http, hostHeaders, token);
                        }
                    }

                    break;
                }
                catch (SafeDownloadException ex) when ((ex.StatusCode == 429 || ex.StatusCode == 503) && attempt < MaxAttempts)
                {
                    var wait = ex.RetryAfter ?? TimeSpan.FromSeconds(5 * Math.Pow(3, attempt - 1));

                    if (wait > MaxRetryWait)
                    {
                        throw new SafeDownloadException(host, $"{host} asked Scholarr to wait {wait}; giving up on this copy", false);
                    }

                    wait += TimeSpan.FromMilliseconds(_jitter.Next(0, 1000));
                    _logger.Debug("{0} asked Scholarr to slow down; retrying in {1:0.0}s", host, wait.TotalSeconds);
                    download.Status = DownloadItemStatus.Queued;
                    await Delay(wait, token);
                }
            }

            if (!StartsWithPdfMagic(partial))
            {
                File.Delete(partial);
                throw new SafeDownloadException(host, $"{host} did not send a PDF", false);
            }

            if (md5 != null && !Md5Matches(partial, md5))
            {
                File.Delete(partial);
                throw new SafeDownloadException(host, $"{host} sent a PDF that doesn't match its checksum", false);
            }

            var pdf = Path.Combine(download.Folder, name);
            File.Move(partial, pdf, true);
            File.WriteAllText(Path.Combine(download.Folder, DoneFile), string.Empty);

            download.Size = new FileInfo(pdf).Length;
            download.Status = DownloadItemStatus.Completed;
            _logger.Info("Downloaded {0} from {1}", download.Title, host);
        }

        private static bool Md5Matches(string path, string md5)
        {
            using var stream = File.OpenRead(path);
            using var hash = MD5.Create();

            return Convert.ToHexString(hash.ComputeHash(stream)).Equals(md5, StringComparison.OrdinalIgnoreCase);
        }

        public static bool StartsWithPdfMagic(string path)
        {
            var header = new byte[PdfMagic.Length];

            using var stream = File.OpenRead(path);

            return stream.Read(header, 0, header.Length) == header.Length && header.SequenceEqual(PdfMagic);
        }

        // The release title, at most 150 characters. A long work title is shortened, never the
        // "[version, host] PDF" label at the end, which the import reads the quality from (#52)
        public static string FileName(string title)
        {
            const int max = 150;
            var name = Organizer.FileNameBuilder.CleanFileName(title);

            if (name.Length > max)
            {
                var label = name.LastIndexOf(" [", StringComparison.Ordinal);
                var suffix = label > 0 && name.Length - label < max / 2 ? name.Substring(label) : string.Empty;

                name = name.Substring(0, max - suffix.Length).TrimEnd() + suffix;
            }

            return name + ".pdf";
        }

        // The status goes last: whoever sees it must find the reason and the log line there (#97)
        private void Fail(DirectDownload download, string message)
        {
            download.Message = message;

            try
            {
                File.WriteAllText(Path.Combine(download.Folder, FailedFile), message);
            }
            catch (IOException ex)
            {
                _logger.Warn(ex, "Could not record the failed download of {0}", download.Title);
            }

            _logger.Warn("Direct download of {0} failed: {1}", download.Title, message);
            download.Status = DownloadItemStatus.Failed;
        }
    }
}
