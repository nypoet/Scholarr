using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Common.Http.Egress;
using NzbDrone.Common.Http.Proxy;
using NzbDrone.Test.Common;

namespace NzbDrone.Common.Test.Http.Egress
{
    // #63: the safe downloader against a local server. public.test and mixed.test resolve to it;
    // the test policy treats 127.0.0.1 as public and applies the real rules to every other address.
    [TestFixture]
    public class SafeHttpClientFixture : TestBase
    {
        private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\n% test paper\n%%EOF\n");

        private TestWebServer _server;
        private Mock<IHttpProxySettingsProvider> _proxySettings;
        private SafeHttpClient _subject;

        private class TestPolicy : IEgressPolicy
        {
            private readonly EgressPolicy _real = new (null);

            public string RefusalReason(IPAddress address) => IPAddress.Loopback.Equals(address) ? null : _real.RefusalReason(address);
        }

        private class TestResolver : IEgressResolver
        {
            public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken) => Task.FromResult(host switch
            {
                "public.test" => new[] { IPAddress.Loopback },
                "private.test" => new[] { IPAddress.Parse("10.0.0.1") },
                "metadata.test" => new[] { IPAddress.Parse("169.254.169.254"), IPAddress.Parse("::ffff:10.0.0.1") },
                "mixed.test" => new[] { IPAddress.Parse("10.0.0.1"), IPAddress.Loopback },
                _ => throw new System.Net.Sockets.SocketException(11001)
            });
        }

        [SetUp]
        public void Setup()
        {
            _server = new TestWebServer();
            _proxySettings = new Mock<IHttpProxySettingsProvider>();
            _subject = Create(new TestPolicy());
        }

        [TearDown]
        public void TearDown()
        {
            _server.Dispose();
        }

        private SafeHttpClient Create(IEgressPolicy policy)
        {
            var proxyFactory = new Mock<ICreateManagedWebProxy>();
            proxyFactory.Setup(p => p.GetWebProxy(It.IsAny<HttpProxySettings>()))
                .Returns((HttpProxySettings s) => new WebProxy($"http://{s.Host}:{s.Port}"));
            var userAgent = new Mock<IUserAgentBuilder>();
            userAgent.Setup(u => u.GetUserAgent(It.IsAny<bool>())).Returns("Scholarr/test");

            return new SafeHttpClient(policy, new TestResolver(), _proxySettings.Object, proxyFactory.Object, userAgent.Object, LogManager.GetCurrentClassLogger())
            {
                Limits = new SafeDownloadLimits { MaxBytes = 1000, IdleTimeout = TimeSpan.FromSeconds(2), ConnectTimeout = TimeSpan.FromSeconds(2) }
            };
        }

        private string Url(string host, string path) => $"http://{host}:{_server.Port}{path}";

        private async Task<byte[]> Download(string url)
        {
            using var stream = new MemoryStream();
            await _subject.DownloadAsync(url, stream);
            return stream.ToArray();
        }

        private SafeDownloadException Refusal(string url)
        {
            var ex = Assert.ThrowsAsync<SafeDownloadException>(() => Download(url));
            return ex;
        }

        private void GivenPdf(string path = "/paper.pdf")
        {
            _server.Routes[path] = TestWebServer.Respond("200 OK", $"Content-Type: application/pdf\r\nContent-Length: {Pdf.Length}\r\n", Pdf);
        }

        [Test]
        public async Task should_download_from_a_public_address()
        {
            GivenPdf();

            using var stream = new MemoryStream();
            var result = await _subject.DownloadAsync(Url("public.test", "/paper.pdf"), stream);

            stream.ToArray().Should().Equal(Pdf);
            result.ContentType.Should().Be("application/pdf");
            result.Length.Should().Be(Pdf.Length);
            _server.RequestLines.Should().ContainSingle().Which.Should().Be("GET /paper.pdf HTTP/1.1");
        }

        [Test]
        public void real_rules_should_refuse_the_scholarr_host_itself()
        {
            GivenPdf();
            _subject = Create(new EgressPolicy(null));

            var ex = Refusal(Url("127.0.0.1", "/paper.pdf"));

            ex.IsRefused.Should().BeTrue();
            ex.Message.Should().Contain("loopback");
            _server.RequestLines.Should().BeEmpty();
        }

        [TestCase("http://10.0.0.1/admin", "private network")]
        [TestCase("http://169.254.169.254/latest/meta-data/", "link-local or cloud metadata")]
        [TestCase("http://[::ffff:10.0.0.1]/", "private network")]
        [TestCase("http://[fd00:ec2::254]/", "cloud metadata")]
        [TestCase("http://private.test/secret", "private network")]
        [TestCase("http://metadata.test/", "link-local or cloud metadata, private network")]
        public void should_refuse_private_addresses_before_connecting(string url, string reason)
        {
            var ex = Refusal(url);

            ex.IsRefused.Should().BeTrue();
            ex.Message.Should().Contain(reason).And.NotContain("/admin").And.NotContain("/secret");
        }

        [Test]
        public async Task should_connect_only_to_the_public_address_of_a_mixed_host()
        {
            GivenPdf();

            (await Download(Url("mixed.test", "/paper.pdf"))).Should().Equal(Pdf);
        }

        [TestCase("ftp://public.test/paper.pdf")]
        [TestCase("file:///etc/passwd")]
        [TestCase("/relative/paper.pdf")]
        public void should_refuse_links_that_are_not_http(string url)
        {
            Refusal(url).IsRefused.Should().BeTrue();
        }

        // #80: a publisher token goes to the link's own host only
        [Test]
        public async Task should_send_host_headers_to_the_links_own_host()
        {
            GivenPdf();
            _server.Routes["/r"] = TestWebServer.Redirect("/paper.pdf");
            var headers = new System.Collections.Generic.Dictionary<string, string> { { "Wiley-TDM-Client-Token", "test-wiley-token" } };

            using var stream = new MemoryStream();
            await _subject.DownloadAsync(Url("public.test", "/r"), stream, 1000, HttpPolicy.Allow, headers);

            stream.ToArray().Should().Equal(Pdf);
            _server.RequestHeaders.Should().HaveCount(2).And.OnlyContain(h => h.Contains("Wiley-TDM-Client-Token: test-wiley-token"));
        }

        [Test]
        public async Task should_not_send_host_headers_after_a_redirect_to_another_host()
        {
            GivenPdf();
            _server.Routes["/r"] = TestWebServer.Redirect(Url("127.0.0.1", "/paper.pdf"));
            var headers = new System.Collections.Generic.Dictionary<string, string> { { "Wiley-TDM-Client-Token", "test-wiley-token" } };

            using var stream = new MemoryStream();
            await _subject.DownloadAsync(Url("public.test", "/r"), stream, 1000, HttpPolicy.Allow, headers);

            stream.ToArray().Should().Equal(Pdf);
            _server.RequestLines.Should().HaveCount(2);
            _server.RequestHeaders.First().Should().Contain("test-wiley-token");
            _server.RequestHeaders.Last().Should().NotContain("test-wiley-token");
        }

        [Test]
        public void should_check_every_redirect()
        {
            _server.Routes["/r1"] = TestWebServer.Redirect("/r2");
            _server.Routes["/r2"] = TestWebServer.Redirect("http://private.test/secret");

            var ex = Refusal(Url("public.test", "/r1"));

            ex.IsRefused.Should().BeTrue();
            ex.Host.Should().Be("private.test");
            _server.RequestLines.Should().Equal("GET /r1 HTTP/1.1", "GET /r2 HTTP/1.1");
        }

        [Test]
        public void should_refuse_a_redirect_to_cloud_metadata()
        {
            _server.Routes["/r"] = TestWebServer.Redirect("http://169.254.169.254/latest/meta-data/iam");

            Refusal(Url("public.test", "/r")).Message.Should().Contain("link-local or cloud metadata");
        }

        [Test]
        public async Task should_follow_up_to_five_redirects()
        {
            GivenPdf();
            _server.Routes["/r5"] = TestWebServer.Redirect("/r4");
            _server.Routes["/r4"] = TestWebServer.Redirect("/r3");
            _server.Routes["/r3"] = TestWebServer.Redirect("/r2");
            _server.Routes["/r2"] = TestWebServer.Redirect("/r1");
            _server.Routes["/r1"] = TestWebServer.Redirect("/paper.pdf");

            (await Download(Url("public.test", "/r5"))).Should().Equal(Pdf);

            _server.Routes["/r6"] = TestWebServer.Redirect("/r5");
            Refusal(Url("public.test", "/r6")).Message.Should().Contain("More than 5 redirects");
        }

        // #76: Direct's setting decides whether plain http is fine
        [Test]
        public void redirects_to_plain_http_should_follow_the_policy()
        {
            var https = new Uri("https://doi.org/10.14257/ijsia.2013.7.6.36");
            var http = new Uri("http://article.nadiapub.com/IJSIA/vol7_no6/37.pdf");

            SafeHttpClient.CheckRedirect(https, http, HttpPolicy.Allow).Should().Be(http);
            SafeHttpClient.CheckRedirect(new Uri("http://eudl.eu/pdf/1"), http).Should().Be(http);

            Assert.Throws<SafeDownloadException>(() => SafeHttpClient.CheckRedirect(https, http)).IsPlainHttp.Should().BeTrue();
            Assert.Throws<SafeDownloadException>(() => SafeHttpClient.CheckRedirect(https, http, HttpPolicy.Refuse)).Message.Should().Be("doi.org redirected from https to http");
            Assert.Throws<SafeDownloadException>(() => SafeHttpClient.CheckRedirect(new Uri("http://eudl.eu/pdf/1"), http, HttpPolicy.Refuse)).Message.Should().Be("eudl.eu redirected to plain http");
            Assert.Throws<SafeDownloadException>(() => SafeHttpClient.CheckRedirect(https, new Uri("file:///etc/passwd"), HttpPolicy.Allow)).IsPlainHttp.Should().BeFalse();
        }

        [Test]
        public async Task plain_http_links_should_follow_the_policy()
        {
            GivenPdf();

            using var stream = new MemoryStream();
            await _subject.DownloadAsync(Url("public.test", "/paper.pdf"), stream, 1000, HttpPolicy.Allow);
            stream.ToArray().Should().Equal(Pdf);

            var ex = Assert.ThrowsAsync<SafeDownloadException>(() => _subject.DownloadAsync(Url("public.test", "/paper.pdf"), new MemoryStream(), 1000, HttpPolicy.Refuse));
            ex.IsPlainHttp.Should().BeTrue();
            ex.Message.Should().Be("public.test offers this link only over plain http");
        }

        [Test]
        public void should_refuse_https_to_http_and_non_http_redirects()
        {
            var from = new Uri("https://www.mdpi.com/paper");

            SafeHttpClient.CheckRedirect(from, new Uri("/paper.pdf", UriKind.Relative)).Should().Be(new Uri("https://www.mdpi.com/paper.pdf"));
            SafeHttpClient.CheckRedirect(new Uri("http://arxiv.org/abs/1"), new Uri("https://arxiv.org/abs/1")).Scheme.Should().Be("https");
            Assert.Throws<SafeDownloadException>(() => SafeHttpClient.CheckRedirect(from, new Uri("http://www.mdpi.com/paper.pdf")));
            Assert.Throws<SafeDownloadException>(() => SafeHttpClient.CheckRedirect(from, new Uri("file:///etc/passwd")));
        }

        [Test]
        public void should_refuse_a_file_larger_than_the_limit()
        {
            var big = new byte[5000];
            _server.Routes["/declared"] = TestWebServer.Respond("200 OK", $"Content-Length: {big.Length}\r\n", big);
            _server.Routes["/undeclared"] = TestWebServer.Respond("200 OK", string.Empty, big);

            Refusal(Url("public.test", "/declared")).Message.Should().Contain("offered 5000 bytes");
            Refusal(Url("public.test", "/undeclared")).Message.Should().Contain("more than the 1000 byte limit");
        }

        [Test]
        public void should_give_up_when_the_server_stops_sending()
        {
            _server.Routes["/stall"] = async stream =>
            {
                await TestWebServer.Respond("200 OK", "Content-Length: 500\r\n", new byte[10])(stream);
                await Task.Delay(TimeSpan.FromSeconds(10));
            };

            var ex = Refusal(Url("public.test", "/stall"));

            ex.IsRefused.Should().BeFalse();
            ex.Message.Should().Contain("stopped sending data");
        }

        [Test]
        public void should_report_an_error_answer_without_the_link()
        {
            var ex = Refusal(Url("public.test", "/missing?token=secret"));

            ex.IsRefused.Should().BeFalse();
            ex.Message.Should().Be("public.test answered 404 Not Found").And.NotContain("token");
        }

        [Test]
        public async Task should_write_the_file_only_when_the_download_completes()
        {
            GivenPdf();
            _server.Routes["/big"] = TestWebServer.Respond("200 OK", string.Empty, new byte[5000]);
            var path = Path.Combine(TempFolder, "download", "paper.pdf");
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            Assert.ThrowsAsync<SafeDownloadException>(() => _subject.DownloadFileAsync(Url("public.test", "/big"), path));
            Directory.GetFiles(Path.GetDirectoryName(path)).Should().BeEmpty();

            await _subject.DownloadFileAsync(Url("public.test", "/paper.pdf"), path);
            File.ReadAllBytes(path).Should().Equal(Pdf);
            Directory.GetFiles(Path.GetDirectoryName(path)).Should().ContainSingle();
        }

        // Through a proxy the host is checked before the request, so a private host never reaches it
        [Test]
        public async Task should_check_the_host_before_using_a_proxy()
        {
            GivenPdf();
            _proxySettings.Setup(p => p.GetProxySettings(It.IsAny<HttpUri>()))
                .Returns(new HttpProxySettings(ProxyType.Http, "127.0.0.1", _server.Port, string.Empty, false));

            Refusal("http://private.test/secret").IsRefused.Should().BeTrue();
            _server.RequestLines.Should().BeEmpty();

            (await Download("http://public.test/paper.pdf")).Should().Equal(Pdf);
            _server.RequestLines.Should().ContainSingle().Which.Should().Be("GET http://public.test/paper.pdf HTTP/1.1");
        }

        // Cover downloads first read a file's headers with a zero-byte range
        [Test]
        public async Task should_return_the_headers_of_a_range_request()
        {
            _server.Routes["/cover.jpg"] = TestWebServer.Respond("206 Partial Content", "Content-Range: bytes 0-0/48213\r\nLast-Modified: Tue, 01 Dec 2026 10:00:00 GMT\r\nContent-Length: 1\r\n", new byte[1]);

            using var stream = new MemoryStream();
            var result = await _subject.DownloadAsync(Url("public.test", "/cover.jpg"), stream, "bytes=0-0");

            result.Headers.Get("content-range").Should().Be("bytes 0-0/48213");
            result.Headers.LastModified.Should().Be(new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc));
        }
    }
}
