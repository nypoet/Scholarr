using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Http.Egress;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Arxiv;

namespace NzbDrone.Core.Download.Clients.Direct
{
    public class DirectDownload
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Url { get; set; }
        public string ForeignBookId { get; set; }
        public string Folder { get; set; }
        public DownloadItemStatus Status { get; set; }
        public string Message { get; set; }
        public long Size { get; set; }
    }

    public interface IDirectDownloadService
    {
        string Enqueue(string root, string title, string url, string foreignBookId);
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
        private readonly Logger _logger;

        private readonly ConcurrentDictionary<string, DirectDownload> _active = new ();
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _cancel = new ();
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _hosts = new ();
        private readonly SemaphoreSlim _total = new (MaxConcurrent);
        private readonly Random _jitter = new ();

        public DirectDownloadService(ISafeHttpClient safeHttpClient, IRateLimitService rateLimitService, IConfigService configService, Logger logger)
        {
            _safeHttpClient = safeHttpClient;
            _configService = configService;
            _rateLimitService = rateLimitService;
            _logger = logger;
        }

        // For tests: how long to wait before retrying; the real one sleeps
        public Func<TimeSpan, CancellationToken, Task> Delay { get; set; } = Task.Delay;

        public string Enqueue(string root, string title, string url, string foreignBookId)
        {
            SafeHttpClient.ParseLink(url);

            var download = new DirectDownload
            {
                Id = "direct-" + Guid.NewGuid().ToString("N"),
                Title = title,
                Url = url,
                ForeignBookId = foreignBookId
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
                var hostSlot = IsArxiv(host) ?
                    ProviderHttpClient.ConnectionSlot(ArxivProxy.Limits) :
                    _hosts.GetOrAdd(host, _ => new SemaphoreSlim(1));

                await hostSlot.WaitAsync(token);

                try
                {
                    await _total.WaitAsync(token);

                    try
                    {
                        await FetchAsync(download, host, token);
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
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Fail(download, ex is SafeDownloadException ? ex.Message : $"Download failed: {ex.Message}");
                _logger.Warn("Direct download of {0} failed: {1}", download.Title, download.Message);
            }
            finally
            {
                _active.TryRemove(download.Id, out _);
                _cancel.TryRemove(download.Id, out _);
            }
        }

        private async Task FetchAsync(DirectDownload download, string host, CancellationToken token)
        {
            var name = FileName(download.Title);
            var partial = Path.Combine(download.Folder, name + PartialExtension);

            for (var attempt = 1; ; attempt++)
            {
                if (IsArxiv(host))
                {
                    await _rateLimitService.WaitAndPulseAsync(ArxivProxy.Limits.Name, ArxivProxy.Limits.MinInterval);
                }

                download.Status = DownloadItemStatus.Downloading;

                try
                {
                    await using (var target = new FileStream(partial, FileMode.Create, FileAccess.Write))
                    {
                        // No bigger than import accepts (#65)
                        await _safeHttpClient.DownloadAsync(download.Url, target, _configService.MaximumDocumentSize * 1024L * 1024L, token);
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

            var pdf = Path.Combine(download.Folder, name);
            File.Move(partial, pdf, true);
            File.WriteAllText(Path.Combine(download.Folder, DoneFile), string.Empty);

            download.Size = new FileInfo(pdf).Length;
            download.Status = DownloadItemStatus.Completed;
            _logger.Info("Downloaded {0} from {1}", download.Title, host);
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

        private void Fail(DirectDownload download, string message)
        {
            download.Status = DownloadItemStatus.Failed;
            download.Message = message;

            try
            {
                File.WriteAllText(Path.Combine(download.Folder, FailedFile), message);
            }
            catch (IOException ex)
            {
                _logger.Warn(ex, "Could not record the failed download of {0}", download.Title);
            }
        }
    }
}
