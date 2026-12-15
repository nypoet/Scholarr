using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Http.Proxy;

namespace NzbDrone.Common.Http.Egress
{
    public interface ISafeHttpClient
    {
        // Downloads a link found in metadata into the stream, following the egress rules
        Task<SafeDownload> DownloadAsync(string url, Stream target, CancellationToken cancellationToken = default);

        // As above, asking only for a byte range such as "bytes=0-0" (to read a file's headers)
        Task<SafeDownload> DownloadAsync(string url, Stream target, string range, CancellationToken cancellationToken = default);

        // As above, with a size limit other than the default (e.g. the import cap for documents)
        Task<SafeDownload> DownloadAsync(string url, Stream target, long maxBytes, CancellationToken cancellationToken = default);

        // As above, with a rule for plain http other than the default (#76)
        Task<SafeDownload> DownloadAsync(string url, Stream target, long maxBytes, HttpPolicy http, CancellationToken cancellationToken = default);

        // As above, sending extra headers (such as a publisher's API token, #80) to the link's own
        // host only: never after a redirect to another host
        Task<SafeDownload> DownloadAsync(string url, Stream target, long maxBytes, HttpPolicy http, IReadOnlyDictionary<string, string> hostHeaders, CancellationToken cancellationToken = default);

        // As above, into a file; nothing is left behind if the download fails
        Task<SafeDownload> DownloadFileAsync(string url, string path, CancellationToken cancellationToken = default);
    }

    // What a download may do over plain http (#76)
    public enum HttpPolicy
    {
        // http links are fetched, but an https link may not redirect to http (the default)
        RefuseDowngrade,

        // Nothing over plain http: not the link, not a redirect
        Refuse,

        // http links and redirects to http are both fine
        Allow
    }

    public class SafeDownload
    {
        public Uri Url { get; set; }
        public string ContentType { get; set; }
        public long Length { get; set; }
        public HttpHeader Headers { get; set; }
    }

    public class SafeDownloadLimits
    {
        public long MaxBytes { get; set; } = 200L * 1024 * 1024;
        public int MaxRedirects { get; set; } = 5;
        public TimeSpan ConnectTimeout { get; set; } = TimeSpan.FromSeconds(30);
        public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromSeconds(60);
        public TimeSpan TotalTimeout { get; set; } = TimeSpan.FromMinutes(15);
    }

    // The one way to fetch links that come from metadata (#63, docs/egress.md). Download clients,
    // indexers and providers the user configures keep using IHttpClient, so they work on the LAN.
    //
    // Without a proxy, every connection resolves the host itself, refuses non-public addresses and
    // connects only to an address it checked, so DNS cannot change the answer in between. With a
    // proxy, the proxy connects, so the host is resolved and checked before each request instead.
    // Redirects are followed here, never by the handler, and each new host is checked again.
    public class SafeHttpClient : ISafeHttpClient
    {
        private readonly IEgressPolicy _policy;
        private readonly IEgressResolver _resolver;
        private readonly IHttpProxySettingsProvider _proxySettingsProvider;
        private readonly ICreateManagedWebProxy _createManagedWebProxy;
        private readonly IUserAgentBuilder _userAgentBuilder;
        private readonly Logger _logger;
        private readonly ConcurrentDictionary<string, System.Net.Http.HttpClient> _clients = new ();

        public SafeHttpClient(IEgressPolicy policy,
                              IEgressResolver resolver,
                              IHttpProxySettingsProvider proxySettingsProvider,
                              ICreateManagedWebProxy createManagedWebProxy,
                              IUserAgentBuilder userAgentBuilder,
                              Logger logger)
        {
            _policy = policy;
            _resolver = resolver;
            _proxySettingsProvider = proxySettingsProvider;
            _createManagedWebProxy = createManagedWebProxy;
            _userAgentBuilder = userAgentBuilder;
            _logger = logger;
        }

        public SafeDownloadLimits Limits { get; set; } = new ();

        public async Task<SafeDownload> DownloadFileAsync(string url, string path, CancellationToken cancellationToken = default)
        {
            var partial = path + ".partial";

            try
            {
                SafeDownload result;

                await using (var file = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    result = await DownloadAsync(url, file, cancellationToken);
                }

                File.Move(partial, path, true);

                return result;
            }
            finally
            {
                if (File.Exists(partial))
                {
                    File.Delete(partial);
                }
            }
        }

        public Task<SafeDownload> DownloadAsync(string url, Stream target, CancellationToken cancellationToken = default)
        {
            return DownloadAsync(url, target, null, cancellationToken);
        }

        public Task<SafeDownload> DownloadAsync(string url, Stream target, string range, CancellationToken cancellationToken = default)
        {
            return DownloadAsync(url, target, range, Limits.MaxBytes, cancellationToken);
        }

        public Task<SafeDownload> DownloadAsync(string url, Stream target, long maxBytes, CancellationToken cancellationToken = default)
        {
            return DownloadAsync(url, target, null, maxBytes, HttpPolicy.RefuseDowngrade, null, cancellationToken);
        }

        public Task<SafeDownload> DownloadAsync(string url, Stream target, long maxBytes, HttpPolicy http, CancellationToken cancellationToken = default)
        {
            return DownloadAsync(url, target, null, maxBytes, http, null, cancellationToken);
        }

        public Task<SafeDownload> DownloadAsync(string url, Stream target, long maxBytes, HttpPolicy http, IReadOnlyDictionary<string, string> hostHeaders, CancellationToken cancellationToken = default)
        {
            return DownloadAsync(url, target, null, maxBytes, http, hostHeaders, cancellationToken);
        }

        private Task<SafeDownload> DownloadAsync(string url, Stream target, string range, long maxBytes, CancellationToken cancellationToken)
        {
            return DownloadAsync(url, target, range, maxBytes, HttpPolicy.RefuseDowngrade, null, cancellationToken);
        }

        private async Task<SafeDownload> DownloadAsync(string url, Stream target, string range, long maxBytes, HttpPolicy http, IReadOnlyDictionary<string, string> hostHeaders, CancellationToken cancellationToken)
        {
            var uri = ParseLink(url);
            var headersHost = uri.IdnHost;
            var headersScheme = uri.Scheme;
            var headersPort = uri.Port;

            if (http == HttpPolicy.Refuse && uri.Scheme == Uri.UriSchemeHttp)
            {
                throw new SafeDownloadException(uri.Host, $"{uri.Host} offers this link only over plain http", true) { IsPlainHttp = true };
            }

            using var total = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            total.CancelAfter(Limits.TotalTimeout);

            for (var redirects = 0; ; redirects++)
            {
                var proxySettings = GetProxySettings(uri);

                if (proxySettings != null)
                {
                    await CheckHostAsync(uri.IdnHost, total.Token);
                }

                var client = proxySettings == null ?
                    _clients.GetOrAdd(string.Empty, _ => CreateClient(null)) :
                    _clients.GetOrAdd(proxySettings.Key, _ => CreateClient(proxySettings));

                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                request.Headers.UserAgent.ParseAdd(_userAgentBuilder.GetUserAgent());

                if (range != null)
                {
                    request.Headers.TryAddWithoutValidation("Range", range);
                }

                // The link's own host and scheme only, so a redirect can't carry a token elsewhere
                if (hostHeaders != null && uri.IdnHost.Equals(headersHost, StringComparison.OrdinalIgnoreCase) && uri.Scheme == headersScheme && uri.Port == headersPort)
                {
                    foreach (var header in hostHeaders)
                    {
                        request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }

                using var response = await SendAsync(client, request, uri, total.Token, cancellationToken);

                if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400 && response.Headers.Location != null)
                {
                    if (redirects >= Limits.MaxRedirects)
                    {
                        throw new SafeDownloadException(uri.Host, $"More than {Limits.MaxRedirects} redirects from {uri.Host}", true);
                    }

                    var next = CheckRedirect(uri, response.Headers.Location, http);
                    _logger.Trace("{0} redirected to {1}", uri.Host, next.Host);
                    uri = next;
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var retryAfter = response.Headers.RetryAfter;

                    throw new SafeDownloadException(uri.Host, $"{uri.Host} answered {(int)response.StatusCode} {response.ReasonPhrase}", false)
                    {
                        StatusCode = (int)response.StatusCode,
                        RetryAfter = retryAfter?.Delta ?? (retryAfter?.Date - DateTimeOffset.UtcNow)
                    };
                }

                if (response.Content.Headers.ContentLength > maxBytes)
                {
                    throw new SafeDownloadException(uri.Host, $"{uri.Host} offered {response.Content.Headers.ContentLength} bytes, more than the {maxBytes} byte limit", true);
                }

                var length = await CopyAsync(response, target, uri, maxBytes, total.Token, cancellationToken);

                return new SafeDownload
                {
                    Url = uri,
                    ContentType = response.Content.Headers.ContentType?.MediaType,
                    Length = length,
                    Headers = Headers(response)
                };
            }
        }

        public static Uri ParseLink(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new SafeDownloadException(null, "Only http and https links can be downloaded", true);
            }

            return uri;
        }

        // A redirect may go to any public http or https link; whether it may go to plain http depends
        // on the policy, and by default never from https down to http
        public static Uri CheckRedirect(Uri from, Uri location, HttpPolicy http = HttpPolicy.RefuseDowngrade)
        {
            var next = location.IsAbsoluteUri ? location : new Uri(from, location);

            if (next.Scheme != Uri.UriSchemeHttp && next.Scheme != Uri.UriSchemeHttps)
            {
                throw new SafeDownloadException(from.Host, $"{from.Host} redirected to a link that is not http or https", true);
            }

            var refused = next.Scheme == Uri.UriSchemeHttp &&
                          (http == HttpPolicy.Refuse || (http == HttpPolicy.RefuseDowngrade && from.Scheme == Uri.UriSchemeHttps));

            if (refused)
            {
                var message = from.Scheme == Uri.UriSchemeHttps ? $"{from.Host} redirected from https to http" : $"{from.Host} redirected to plain http";

                throw new SafeDownloadException(from.Host, message, true) { IsPlainHttp = true };
            }

            return next;
        }

        // The host's addresses that may be reached; refuses the host when there are none
        public async Task<IPAddress[]> CheckHostAsync(string host, CancellationToken cancellationToken)
        {
            host = host.Trim('[', ']');

            IPAddress[] addresses;

            if (IPAddress.TryParse(host, out var literal))
            {
                addresses = new[] { literal };
            }
            else
            {
                try
                {
                    addresses = await _resolver.ResolveAsync(host, cancellationToken);
                }
                catch (SocketException ex)
                {
                    throw new SafeDownloadException(host, $"{host} could not be found", false, ex);
                }
            }

            var allowed = addresses.Where(a => _policy.RefusalReason(a) == null).ToArray();

            if (!allowed.Any())
            {
                var reasons = addresses.Select(a => _policy.RefusalReason(a)).Distinct();
                throw new SafeDownloadException(host, $"Refused {host}: it is not a public internet address ({string.Join(", ", reasons)})", true);
            }

            return allowed;
        }

        // Readarr's HttpUri cannot parse IPv6 literals; such links get the proxy without its bypass list
        private HttpProxySettings GetProxySettings(Uri uri)
        {
            try
            {
                return _proxySettingsProvider.GetProxySettings(new HttpUri(uri.ToString()));
            }
            catch (ArgumentException)
            {
                return _proxySettingsProvider.GetProxySettings();
            }
        }

        private System.Net.Http.HttpClient CreateClient(HttpProxySettings proxySettings)
        {
            var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.All,
                ConnectTimeout = Limits.ConnectTimeout,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2)
            };

            if (proxySettings == null)
            {
                handler.UseProxy = false;
                handler.ConnectCallback = ConnectToCheckedAddressAsync;
            }
            else
            {
                handler.Proxy = _createManagedWebProxy.GetWebProxy(proxySettings);
            }

            return new System.Net.Http.HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        }

        private async ValueTask<Stream> ConnectToCheckedAddressAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
        {
            var addresses = await CheckHostAsync(context.DnsEndPoint.Host, cancellationToken);
            Exception last = null;

            foreach (var address in addresses)
            {
                var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

                try
                {
                    await socket.ConnectAsync(new IPEndPoint(address, context.DnsEndPoint.Port), cancellationToken);

                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch (SocketException ex)
                {
                    socket.Dispose();
                    last = ex;
                }
            }

            throw last;
        }

        private async Task<HttpResponseMessage> SendAsync(System.Net.Http.HttpClient client, HttpRequestMessage request, Uri uri, CancellationToken total, CancellationToken caller)
        {
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(total);
            idle.CancelAfter(Limits.IdleTimeout + Limits.ConnectTimeout);

            try
            {
                return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, idle.Token);
            }
            catch (HttpRequestException ex) when (FindRefusal(ex) is { } refusal)
            {
                throw refusal;
            }
            catch (HttpRequestException ex)
            {
                throw new SafeDownloadException(uri.Host, $"Could not download from {uri.Host}: {ex.Message}", false, ex);
            }
            catch (OperationCanceledException ex) when (!caller.IsCancellationRequested)
            {
                throw new SafeDownloadException(uri.Host, $"{uri.Host} did not answer in time", false, ex);
            }
        }

        private async Task<long> CopyAsync(HttpResponseMessage response, Stream target, Uri uri, long maxBytes, CancellationToken total, CancellationToken caller)
        {
            var buffer = new byte[81920];
            long length = 0;

            await using var source = await response.Content.ReadAsStreamAsync(total);

            while (true)
            {
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(total);
                idle.CancelAfter(Limits.IdleTimeout);

                int read;

                try
                {
                    read = await source.ReadAsync(buffer, idle.Token);
                }
                catch (OperationCanceledException ex) when (!caller.IsCancellationRequested)
                {
                    throw new SafeDownloadException(uri.Host, $"{uri.Host} stopped sending data", false, ex);
                }
                catch (IOException ex)
                {
                    throw new SafeDownloadException(uri.Host, $"The download from {uri.Host} broke off", false, ex);
                }

                if (read == 0)
                {
                    return length;
                }

                length += read;

                if (length > maxBytes)
                {
                    throw new SafeDownloadException(uri.Host, $"{uri.Host} sent more than the {maxBytes} byte limit", true);
                }

                await target.WriteAsync(buffer.AsMemory(0, read), total);
            }
        }

        private static HttpHeader Headers(HttpResponseMessage response)
        {
            var headers = response.Headers.ToNameValueCollection();
            headers.Add(response.Content.Headers.ToNameValueCollection());

            return new HttpHeader(headers);
        }

        private static SafeDownloadException FindRefusal(Exception ex)
        {
            for (var inner = ex; inner != null; inner = inner.InnerException)
            {
                if (inner is SafeDownloadException refusal)
                {
                    return refusal;
                }
            }

            return null;
        }
    }
}
