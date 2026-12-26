using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using NzbDrone.Common.Http.Egress;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Clients.Direct;
using NzbDrone.Core.MetadataSource.Crossref;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.MetadataSource.Pmc;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Download.DownloadClientTests.DirectTests
{
    // #64: the Direct client's downloads, with Hayajneh's open paper as the example
    [TestFixture]
    public class DirectDownloadServiceFixture : CoreTest<DirectDownloadService>
    {
        private const string Title = "Thaier S. Hayajneh - Healthcare Blockchain System (2018) [Published Version, link.springer.com] PDF";
        private const string Url = "https://link.springer.com/content/pdf/10.1007/s10916-018-0982-x.pdf";
        private const string ArxivUrl = "https://arxiv.org/pdf/2511.02864v3";
        private const string CachedUrl = "https://content.openalex.org/works/W2805383889.pdf?api_key=sEcReTkEy123";
        private const string PmcLink = "https://pmc.ncbi.nlm.nih.gov/articles/PMC5677002/pdf/";
        private const string CloudUrl = "https://pmc-oa-opendata.s3.amazonaws.com/PMC5677002.1/PMC5677002.1.pdf";
        private const string HttpUrl = "http://article.nadiapub.com/IJSIA/vol7_no6/37.pdf";
        private const string MdpiUrl = "https://www.mdpi.com/2224-2708/8/3/42/pdf";
        private const string CrossrefUrl = "https://publications.eai.eu/index.php/phat/article/download/1290/1111";
        private const string WileyUrl = "https://api.wiley.com/onlinelibrary/tdm/v1/articles/10.1002%2Fsec.1234";
        private const string WileyTitle = "Thaier S. Hayajneh - Modeling and optimization of the lightweight HIGHT block cipher design (2016) [Published Version, Wiley TDM, needs access] PDF";
        private const string JsanUrl = "https://mdpi-res.com/d_attachment/jsan/jsan-08-00042/article_deploy/jsan-08-00042.pdf";

        private string _root;
        private Queue<Func<Stream, Task<SafeDownload>>> _answers;
        private List<TimeSpan> _waits;

        [SetUp]
        public void Setup()
        {
            _root = Path.Combine(TempFolder, "downloads");
            Directory.CreateDirectory(_root);
            _answers = new Queue<Func<Stream, Task<SafeDownload>>>();
            _waits = new List<TimeSpan>();

            Mocker.GetMock<ISafeHttpClient>()
                .Setup(c => c.DownloadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()))
                .Returns<string, Stream, long, HttpPolicy, CancellationToken>((url, target, maxBytes, http, token) => _answers.Dequeue()(target));

            Mocker.GetMock<IConfigService>()
                .SetupGet(c => c.MaximumDocumentSize)
                .Returns(200);

            Subject.Delay = (wait, token) =>
            {
                _waits.Add(wait);
                return Task.CompletedTask;
            };
        }

        private void GivenAnswer(string body)
        {
            _answers.Enqueue(async target =>
            {
                var bytes = Encoding.ASCII.GetBytes(body);
                await target.WriteAsync(bytes);
                return new SafeDownload { Length = bytes.Length };
            });
        }

        private void GivenError(int status, TimeSpan? retryAfter = null)
        {
            _answers.Enqueue(_ => throw new SafeDownloadException("link.springer.com", $"link.springer.com answered {status}", false)
            {
                StatusCode = status,
                RetryAfter = retryAfter
            });
        }

        private DirectDownload WaitFor(string id, DirectDownloadService service = null)
        {
            service ??= Subject;

            for (var i = 0; i < 200; i++)
            {
                var item = service.GetItems(_root).Single(d => d.Id == id);

                if (item.Status == DownloadItemStatus.Completed || item.Status == DownloadItemStatus.Failed)
                {
                    return item;
                }

                Thread.Sleep(25);
            }

            throw new TimeoutException("The download did not finish");
        }

        [Test]
        public void should_download_the_pdf_into_its_own_folder()
        {
            GivenAnswer("%PDF-1.7 paper");

            var id = Subject.Enqueue(_root, Title, Url, "W2805383889");
            var item = WaitFor(id);

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Title.Should().Be(Title);
            item.ForeignBookId.Should().Be("W2805383889");
            item.Folder.Should().Be(Path.Combine(_root, id));
            Directory.GetFiles(item.Folder, "*.pdf").Should().ContainSingle()
                .Which.Should().EndWith("Healthcare Blockchain System (2018) [Published Version, link.springer.com] PDF.pdf");
            Directory.GetFiles(item.Folder, "*.partial").Should().BeEmpty();
        }

        // #65: never download more than import accepts
        [Test]
        public void should_download_no_more_than_the_document_size_cap()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.MaximumDocumentSize).Returns(50);
            GivenAnswer("%PDF-1.7 paper");

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            Mocker.GetMock<ISafeHttpClient>()
                .Verify(c => c.DownloadAsync(Url, It.IsAny<Stream>(), 50L * 1024 * 1024, It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [Test]
        public void finished_and_failed_downloads_should_survive_a_restart()
        {
            GivenAnswer("%PDF-1.7 paper");
            GivenAnswer("<html>Sign in</html>");

            var done = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));
            var failed = WaitFor(Subject.Enqueue(_root, Title, Url + "?2", "W2805383889"));

            var restarted = new DirectDownloadService(Mocker.Resolve<ISafeHttpClient>(), Mocker.Resolve<IRateLimitService>(), Mocker.Resolve<IConfigService>(), Mocker.Resolve<IOpenAlexCachedCopy>(), Mocker.Resolve<IPmcCloud>(), Mocker.Resolve<ICrossrefTextMining>(), Mocker.Resolve<IWileyTdm>(), TestLogger);
            var items = restarted.GetItems(_root);

            items.Single(d => d.Id == done.Id).Status.Should().Be(DownloadItemStatus.Completed);
            items.Single(d => d.Id == done.Id).Size.Should().Be(14);
            items.Single(d => d.Id == failed.Id).Status.Should().Be(DownloadItemStatus.Failed);
            items.Single(d => d.Id == failed.Id).Message.Should().Be("link.springer.com did not send a PDF");
        }

        [Test]
        public void imported_download_should_stay_finished_and_not_start_again()
        {
            GivenAnswer("%PDF-1.7 paper");
            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            File.Delete(Directory.GetFiles(item.Folder, "*.pdf").Single());

            var restarted = new DirectDownloadService(Mocker.Resolve<ISafeHttpClient>(), Mocker.Resolve<IRateLimitService>(), Mocker.Resolve<IConfigService>(), Mocker.Resolve<IOpenAlexCachedCopy>(), Mocker.Resolve<IPmcCloud>(), Mocker.Resolve<ICrossrefTextMining>(), Mocker.Resolve<IWileyTdm>(), TestLogger);
            restarted.GetItems(_root).Single().Status.Should().Be(DownloadItemStatus.Completed);
            _answers.Should().BeEmpty();
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        // #97: whoever sees a failed download must find its warning and reason there already
        [Test]
        public void should_be_marked_failed_only_after_the_warning_and_reason_are_recorded()
        {
            GivenAnswer("<html>Sign in</html>");

            DirectDownloadService service = null;
            var atWarning = new List<string>();
            var target = new MethodCallTarget("AtWarning", (_, _) =>
            {
                var item = service.GetItems(_root).Single();
                atWarning.Add($"{item.Status}, {item.Message}, saved: {File.Exists(Path.Combine(item.Folder, DirectDownloadService.FailedFile))}");
            });

            using var logs = new LogFactory();
            var config = new LoggingConfiguration(logs);
            config.AddRule(LogLevel.Warn, LogLevel.Fatal, target);
            logs.Configuration = config;

            service = new DirectDownloadService(Mocker.Resolve<ISafeHttpClient>(), Mocker.Resolve<IRateLimitService>(), Mocker.Resolve<IConfigService>(), Mocker.Resolve<IOpenAlexCachedCopy>(), Mocker.Resolve<IPmcCloud>(), Mocker.Resolve<ICrossrefTextMining>(), Mocker.Resolve<IWileyTdm>(), logs.GetLogger("Direct"));

            var item = WaitFor(service.Enqueue(_root, Title, Url, "W2805383889"), service);

            item.Status.Should().Be(DownloadItemStatus.Failed);
            atWarning.Should().Equal($"Downloading, {item.Message}, saved: True");
        }

        [Test]
        public void should_fail_and_keep_nothing_when_the_file_is_not_a_pdf()
        {
            GivenAnswer("<html>Sign in</html>");

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            Directory.GetFiles(item.Folder).Select(Path.GetFileName).Should().BeEquivalentTo(DirectDownloadService.InfoFile, DirectDownloadService.FailedFile);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_restart_a_download_a_restart_cut_off()
        {
            var folder = Path.Combine(_root, "direct-0123456789abcdef");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, DirectDownloadService.InfoFile), $"{{\"Title\":\"{Title}\",\"Url\":\"{Url}\",\"ForeignBookId\":\"W2805383889\"}}");
            File.WriteAllText(Path.Combine(folder, "half.pdf.partial"), "%PDF-1.7 pa");
            GivenAnswer("%PDF-1.7 paper");

            WaitFor("direct-0123456789abcdef").Status.Should().Be(DownloadItemStatus.Completed);
        }

        [Test]
        public void should_wait_as_asked_after_a_429_and_retry()
        {
            GivenError(429, TimeSpan.FromSeconds(20));
            GivenError(503);
            GivenAnswer("%PDF-1.7 paper");

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889")).Status.Should().Be(DownloadItemStatus.Completed);

            _waits.Should().HaveCount(2);
            _waits[0].Should().BeGreaterOrEqualTo(TimeSpan.FromSeconds(20)).And.BeLessThan(TimeSpan.FromSeconds(21));
            _waits[1].Should().BeGreaterOrEqualTo(TimeSpan.FromSeconds(15)).And.BeLessThan(TimeSpan.FromSeconds(16));
        }

        [Test]
        public void should_give_up_when_asked_to_wait_too_long()
        {
            GivenError(429, TimeSpan.FromHours(1));

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Contain("giving up on this copy");
            _waits.Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_give_up_after_three_attempts()
        {
            GivenError(503);
            GivenError(503);
            GivenError(503);

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889")).Status.Should().Be(DownloadItemStatus.Failed);
            _waits.Should().HaveCount(2);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void arxiv_pdfs_should_share_the_arxiv_limit()
        {
            GivenAnswer("%PDF-1.7 preprint");

            WaitFor(Subject.Enqueue(_root, "Hayajneh - Securing smart contracts (2025) [arXiv 2511.02864v3, arxiv.org] PDF", ArxivUrl, "W1"));

            Mocker.GetMock<IRateLimitService>()
                .Verify(r => r.WaitAndPulseAsync("arXiv", TimeSpan.FromSeconds(3)), Times.Once());
        }

        [Test]
        public void other_hosts_should_not_wait_for_arxiv()
        {
            GivenAnswer("%PDF-1.7 paper");

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            Mocker.GetMock<IRateLimitService>()
                .Verify(r => r.WaitAndPulseAsync(It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Never());
        }

        [Test]
        public void long_titles_should_keep_the_version_label()
        {
            var title = "Thaier S. Hayajneh - Modernizing Contracts Across Industries: A Review of Smart Contract Applications and the Evolving Legal Landscape (2023) [Published Version, publications.eai.eu] PDF";

            var name = DirectDownloadService.FileName(title);

            name.Length.Should().BeLessOrEqualTo(154);
            name.Should().StartWith("Thaier S. Hayajneh - Modernizing Contracts");
            name.Should().EndWith(" [Published Version, publications.eai.eu] PDF.pdf");
            NzbDrone.Core.Parser.QualityParser.ParseQuality(name).Quality.Should().Be(NzbDrone.Core.Qualities.Quality.PublishedPDF);
        }

        [TestCase("ftp://example.org/paper.pdf")]
        [TestCase("file:///etc/passwd")]
        public void should_refuse_links_that_are_not_http(string url)
        {
            Assert.Throws<SafeDownloadException>(() => Subject.Enqueue(_root, Title, url, "W1"));
            Directory.GetDirectories(_root).Should().BeEmpty();
        }

        [Test]
        public void remove_should_delete_the_download_folder()
        {
            GivenAnswer("%PDF-1.7 paper");
            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            Subject.Remove(_root, item.Id);

            Directory.Exists(item.Folder).Should().BeFalse();
            Subject.GetItems(_root).Should().BeEmpty();
        }

        [Test]
        public void remove_should_not_delete_folders_outside_the_download_folder()
        {
            var outside = Path.Combine(TempFolder, "keep");
            Directory.CreateDirectory(outside);

            Subject.Remove(_root, "../keep");

            Directory.Exists(outside).Should().BeTrue();
        }

        // #69: OpenAlex's cached copy when the copy's own link refuses Scholarr
        private void GivenCachedCopy(string url = CachedUrl, string reason = null)
        {
            Mocker.GetMock<IOpenAlexCachedCopy>()
                .Setup(c => c.Find("W2805383889", Title))
                .Returns(new CachedCopy { Url = url, Reason = reason });
        }

        [Test]
        public void should_download_openalex_cached_copy_when_the_copy_refuses()
        {
            GivenCachedCopy();
            GivenError(403);
            GivenAnswer("%PDF-1.7 cached paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Url.Should().Be(Url);
            Directory.GetFiles(item.Folder, "*.pdf").Should().ContainSingle();
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(CachedUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
            Mocker.GetMock<IRateLimitService>().Verify(r => r.WaitAndPulseAsync(OpenAlexProxy.Limits.Name, OpenAlexProxy.Limits.MinInterval), Times.Once());
            File.ReadAllText(Path.Combine(item.Folder, DirectDownloadService.InfoFile)).Should().NotContain("sEcReTkEy123");
        }

        [Test]
        public void should_try_openalex_cached_copy_when_the_copy_is_not_a_pdf()
        {
            GivenCachedCopy();
            GivenAnswer("<html>Sign in</html>");
            GivenAnswer("%PDF-1.7 cached paper");

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true)).Status.Should().Be(DownloadItemStatus.Completed);
        }

        [Test]
        public void should_keep_the_copy_reason_when_there_is_no_cached_copy()
        {
            GivenCachedCopy(null, "OpenAlex has no cached PDF of the work");
            GivenError(403);

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Be("link.springer.com answered 403");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_give_both_reasons_without_the_key_when_the_cached_copy_fails_too()
        {
            GivenCachedCopy();
            GivenError(403);
            _answers.Enqueue(_ => throw new HttpRequestException("Could not reach " + CachedUrl));

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().StartWith("link.springer.com answered 403; OpenAlex's cached copy failed too");
            item.Message.Should().NotContain("sEcReTkEy123");
            File.ReadAllText(Path.Combine(item.Folder, DirectDownloadService.FailedFile)).Should().NotContain("sEcReTkEy123");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_try_openalex_when_the_setting_is_off()
        {
            GivenCachedCopy();
            GivenError(403);

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", false)).Status.Should().Be(DownloadItemStatus.Failed);

            Mocker.GetMock<IOpenAlexCachedCopy>().Verify(c => c.Find(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_try_openalex_for_an_arxiv_copy()
        {
            GivenCachedCopy();
            _answers.Enqueue(_ => throw new SafeDownloadException("arxiv.org", "arxiv.org answered 404", false) { StatusCode = 404 });

            WaitFor(Subject.Enqueue(_root, Title, ArxivUrl, "W2805383889", true)).Status.Should().Be(DownloadItemStatus.Failed);

            Mocker.GetMock<IOpenAlexCachedCopy>().Verify(c => c.Find(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        // #75: PMC copies come from NIH's cloud service, and a failed copy tries PMC before paying
        private static string Md5(string body)
        {
            return Convert.ToHexString(MD5.HashData(Encoding.ASCII.GetBytes(body))).ToLowerInvariant();
        }

        private void GivenPmcPdf(string md5)
        {
            Mocker.GetMock<IPmcCloud>()
                .Setup(c => c.FindPdfAsync("PMC5677002", Title, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PmcPdf { Url = CloudUrl, Md5 = md5 });
        }

        [Test]
        public void should_fetch_a_pmc_link_from_the_cloud_service()
        {
            GivenPmcPdf(Md5("%PDF-1.7 pmc paper"));
            GivenAnswer("%PDF-1.7 pmc paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, PmcLink, "W2763029738", true));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Url.Should().Be(PmcLink);
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(PmcLink, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Never());
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(CloudUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [Test]
        public void should_refuse_a_pmc_pdf_that_does_not_match_its_checksum()
        {
            GivenPmcPdf(Md5("%PDF-1.7 pmc paper"));
            GivenAnswer("%PDF-1.7 something else");

            var item = WaitFor(Subject.Enqueue(_root, Title, PmcLink, "W2763029738"));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Be("pmc-oa-opendata.s3.amazonaws.com sent a PDF that doesn't match its checksum");
            Directory.GetFiles(item.Folder, "*.pdf*").Should().BeEmpty();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_try_the_works_pmc_copy_before_openalex_cached_copy()
        {
            GivenCachedCopy();
            Mocker.GetMock<IPmcCloud>().Setup(c => c.FindPmcId("W2805383889", Title)).Returns("PMC5677002");
            GivenPmcPdf(Md5("%PDF-1.7 pmc paper"));
            GivenError(403);
            GivenAnswer("%PDF-1.7 pmc paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Url.Should().Be(Url);
            Mocker.GetMock<IOpenAlexCachedCopy>().Verify(c => c.Find(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_try_the_works_pmc_copy_even_with_the_cached_copy_setting_off()
        {
            Mocker.GetMock<IPmcCloud>().Setup(c => c.FindPmcId("W2805383889", Title)).Returns("PMC5677002");
            GivenPmcPdf(Md5("%PDF-1.7 pmc paper"));
            GivenError(403);
            GivenAnswer("%PDF-1.7 pmc paper");

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889")).Status.Should().Be(DownloadItemStatus.Completed);
        }

        [Test]
        public void should_fall_back_to_openalex_when_pmc_fails_too()
        {
            GivenCachedCopy();
            Mocker.GetMock<IPmcCloud>().Setup(c => c.FindPmcId("W2805383889", Title)).Returns("PMC5677002");
            Mocker.GetMock<IPmcCloud>()
                .Setup(c => c.FindPdfAsync("PMC5677002", Title, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new SafeDownloadException(null, "PMC's cloud service has no PDF of PMC5677002", false));
            GivenError(403);
            GivenAnswer("%PDF-1.7 cached paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(CachedUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [Test]
        public void should_give_every_reason_when_all_copies_fail()
        {
            Mocker.GetMock<IPmcCloud>().Setup(c => c.FindPmcId("W2805383889", Title)).Returns("PMC5677002");
            Mocker.GetMock<IPmcCloud>()
                .Setup(c => c.FindPdfAsync("PMC5677002", Title, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new SafeDownloadException(null, "PMC's cloud service has no PDF of PMC5677002", false));
            GivenError(403);

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            item.Message.Should().Be("link.springer.com answered 403; PMC's copy failed too: PMC's cloud service has no PDF of PMC5677002");
            ExceptionVerification.ExpectedWarns(1);
        }

        // #76: plain http only when the Direct client allows it
        [Test]
        public void with_plain_http_off_an_http_link_should_be_tried_over_https()
        {
            GivenAnswer("%PDF-1.5 paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, HttpUrl, "W2805383889"));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Url.Should().Be(HttpUrl);
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync("https://article.nadiapub.com/IJSIA/vol7_no6/37.pdf", It.IsAny<Stream>(), It.IsAny<long>(), HttpPolicy.Refuse, It.IsAny<CancellationToken>()), Times.Once());
        }

        [Test]
        public void with_plain_http_off_an_http_only_link_should_be_refused_naming_the_setting()
        {
            // As SafeHttpClient reports it: nothing listens on the https port
            var cause = new HttpRequestException("Connection refused", new SocketException((int)SocketError.ConnectionRefused));
            _answers.Enqueue(_ => throw new SafeDownloadException("article.nadiapub.com", "Could not download from article.nadiapub.com: Connection refused", false, cause));

            var item = WaitFor(Subject.Enqueue(_root, Title, HttpUrl, "W2805383889"));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Be("article.nadiapub.com offers this link only over plain http (allow plain http in the Direct client's settings)");
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(HttpUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        // #81: name the setting only when plain http could fix the https failure
        [Test]
        public void with_plain_http_off_a_certificate_failure_over_https_should_name_the_setting()
        {
            var cause = new HttpRequestException("The SSL connection could not be established", new AuthenticationException("The remote certificate is invalid"));
            _answers.Enqueue(_ => throw new SafeDownloadException("article.nadiapub.com", "Could not download from article.nadiapub.com: The SSL connection could not be established", false, cause));

            var item = WaitFor(Subject.Enqueue(_root, Title, HttpUrl, "W2805383889"));

            item.Message.Should().Be("article.nadiapub.com offers this link only over plain http (allow plain http in the Direct client's settings)");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void with_plain_http_off_a_refusal_over_https_should_give_the_hosts_answer_not_the_setting()
        {
            _answers.Enqueue(_ => throw new SafeDownloadException("eudl.eu", "eudl.eu answered 403 Forbidden", false) { StatusCode = 403 });

            var item = WaitFor(Subject.Enqueue(_root, Title, "http://eudl.eu/pdf/10.4108/eai.26-5-2020.166352", "W2805383889"));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Be("eudl.eu answered 403 Forbidden (tried over https because plain http is off)");
            item.Message.Should().NotContain("allow plain http");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void with_plain_http_off_an_unknown_host_should_give_the_reason_not_the_setting()
        {
            var cause = new SocketException((int)SocketError.HostNotFound);
            _answers.Enqueue(_ => throw new SafeDownloadException("article.nadiapub.com", "article.nadiapub.com could not be found", false, cause));

            var item = WaitFor(Subject.Enqueue(_root, Title, HttpUrl, "W2805383889"));

            item.Message.Should().Be("article.nadiapub.com could not be found (tried over https because plain http is off)");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void refused_redirect_to_http_should_name_the_setting()
        {
            _answers.Enqueue(_ => throw new SafeDownloadException("doi.org", "doi.org redirected from https to http", true) { IsPlainHttp = true });

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            item.Message.Should().Be("doi.org redirected from https to http (allow plain http in the Direct client's settings)");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void with_plain_http_on_an_http_link_should_be_fetched_as_it_is()
        {
            GivenAnswer("%PDF-1.5 paper");

            WaitFor(Subject.Enqueue(_root, Title, HttpUrl, "W2805383889", allowHttp: true)).Status.Should().Be(DownloadItemStatus.Completed);

            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(HttpUrl, It.IsAny<Stream>(), It.IsAny<long>(), HttpPolicy.Allow, It.IsAny<CancellationToken>()), Times.Once());
            File.ReadAllText(Path.Combine(_root, Directory.GetDirectories(_root).Single(), DirectDownloadService.InfoFile)).Should().Contain("\"AllowHttp\":true");
        }

        // #77: MDPI copies come from MDPI's file server, guessing the journal's web name
        private static readonly MdpiSource Jsan = new () { Doi = "10.3390/jsan8030042", Journal = "Journal of Sensor and Actuator Networks" };

        [Test]
        public void mdpi_copy_should_come_from_the_file_server_trying_each_name()
        {
            GivenError(404);
            GivenAnswer("%PDF-1.7 mdpi paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, MdpiUrl, "W2805383889", mdpi: Jsan));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Url.Should().Be(MdpiUrl);
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(JsanUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(MdpiUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Never());
            Mocker.GetMock<IRateLimitService>().Verify(r => r.WaitAndPulseAsync("MDPI", TimeSpan.FromSeconds(2)), Times.Exactly(2));
        }

        [Test]
        public void mdpi_copy_should_stop_guessing_when_the_file_server_refuses()
        {
            GivenError(403);

            WaitFor(Subject.Enqueue(_root, Title, MdpiUrl, "W2805383889", mdpi: Jsan)).Status.Should().Be(DownloadItemStatus.Failed);

            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void mdpi_copy_should_fall_back_to_pmc_when_the_file_server_has_none()
        {
            Mocker.GetMock<IPmcCloud>().Setup(c => c.FindPmcId("W2805383889", Title)).Returns("PMC5677002");
            GivenPmcPdf(Md5("%PDF-1.7 pmc paper"));
            GivenError(404);
            GivenError(404);
            GivenAnswer("%PDF-1.7 pmc paper");

            WaitFor(Subject.Enqueue(_root, Title, MdpiUrl, "W2805383889", mdpi: Jsan)).Status.Should().Be(DownloadItemStatus.Completed);

            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(CloudUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
        }

        [Test]
        public void mdpi_copy_should_say_the_file_server_has_none()
        {
            GivenError(404);
            GivenError(404);

            var item = WaitFor(Subject.Enqueue(_root, Title, MdpiUrl, "W2805383889", mdpi: Jsan));

            item.Message.Should().Be($"MDPI's file server has no copy of {Title}");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void with_the_mdpi_setting_off_the_mdpi_link_should_be_fetched_as_it_is()
        {
            GivenAnswer("%PDF-1.7 mdpi paper");

            WaitFor(Subject.Enqueue(_root, Title, MdpiUrl, "W2805383889")).Status.Should().Be(DownloadItemStatus.Completed);

            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(MdpiUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
            Mocker.GetMock<IRateLimitService>().Verify(r => r.WaitAndPulseAsync(It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Never());
        }

        // #78: the work's Crossref text-mining link, after PMC and before OpenAlex's paid cache
        private void GivenCrossrefLink()
        {
            Mocker.GetMock<ICrossrefTextMining>().Setup(c => c.FindPdf("W2805383889", Title, Url)).Returns(CrossrefUrl);
        }

        [Test]
        public void crossref_link_should_come_after_pmc_and_before_the_cached_copy()
        {
            GivenCachedCopy();
            GivenCrossrefLink();
            Mocker.GetMock<IPmcCloud>().Setup(c => c.FindPmcId("W2805383889", Title)).Returns("PMC5677002");
            Mocker.GetMock<IPmcCloud>()
                .Setup(c => c.FindPdfAsync("PMC5677002", Title, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new SafeDownloadException(null, "PMC's cloud service has no PDF of PMC5677002", false));
            GivenError(403);
            GivenAnswer("%PDF-1.7 eai paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true, useCrossrefLinks: true));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Url.Should().Be(Url);
            Mocker.GetMock<ISafeHttpClient>().Verify(c => c.DownloadAsync(CrossrefUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<CancellationToken>()), Times.Once());
            Mocker.GetMock<IOpenAlexCachedCopy>().Verify(c => c.Find(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void crossref_link_failing_too_should_give_both_reasons()
        {
            GivenCrossrefLink();
            GivenError(403);
            GivenError(404);

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", useCrossrefLinks: true));

            item.Message.Should().Be("link.springer.com answered 403; Crossref's link failed too: link.springer.com answered 404");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void with_crossref_links_off_crossref_should_not_be_asked()
        {
            GivenCrossrefLink();
            GivenError(403);

            WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889")).Status.Should().Be(DownloadItemStatus.Failed);

            Mocker.GetMock<ICrossrefTextMining>().Verify(c => c.FindPdf(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        // #80: Wiley's TDM API, after PMC and before the Crossref link and OpenAlex's paid cache
        private void GivenWiley()
        {
            Mocker.GetMock<IWileyTdm>()
                .Setup(w => w.Find("W2805383889", Title))
                .Returns(new WileyRequest { Url = WileyUrl, Headers = new Dictionary<string, string> { { WileyTdm.TokenHeader, "test-wiley-token" } } });

            Mocker.GetMock<ISafeHttpClient>()
                .Setup(c => c.DownloadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
                .Returns<string, Stream, long, HttpPolicy, IReadOnlyDictionary<string, string>, CancellationToken>((url, target, maxBytes, http, headers, token) => _answers.Dequeue()(target));
        }

        [Test]
        public void wiley_should_come_before_crossref_and_the_cached_copy_with_its_token()
        {
            GivenCachedCopy();
            GivenCrossrefLink();
            GivenWiley();
            GivenError(403);
            GivenAnswer("%PDF-1.7 wiley paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889", true, useCrossrefLinks: true));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            item.Url.Should().Be(Url);
            Mocker.GetMock<ISafeHttpClient>()
                .Verify(c => c.DownloadAsync(WileyUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.Is<IReadOnlyDictionary<string, string>>(h => h[WileyTdm.TokenHeader] == "test-wiley-token"), It.IsAny<CancellationToken>()), Times.Once());
            Mocker.GetMock<ICrossrefTextMining>().Verify(c => c.FindPdf(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IOpenAlexCachedCopy>().Verify(c => c.Find(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IRateLimitService>().Verify(r => r.WaitAndPulseAsync(WileyTdm.Limits.Name, WileyTdm.Limits.MinInterval), Times.Once());
        }

        [Test]
        public void wiley_refusing_should_fall_through_with_both_reasons()
        {
            GivenWiley();
            GivenError(403);
            _answers.Enqueue(_ => throw new SafeDownloadException(WileyTdm.Host, "api.wiley.com answered 403 Forbidden", false) { StatusCode = 403 });

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Be("link.springer.com answered 403; Wiley's TDM API failed too: Wiley refused this paper (403): this network has no access to it. Remove it from the blocklist to try again from a network with access.");
            item.Message.Should().NotContain("test-wiley-token");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void wiley_token_should_never_be_stored_with_the_download()
        {
            GivenWiley();
            GivenError(403);
            GivenAnswer("%PDF-1.7 wiley paper");

            var item = WaitFor(Subject.Enqueue(_root, Title, Url, "W2805383889"));

            File.ReadAllText(Path.Combine(item.Folder, DirectDownloadService.InfoFile)).Should().NotContain("test-wiley-token");
        }

        // #84: an offer of a Wiley paper with no open copy goes straight to Wiley's API
        private void GivenWileyToken()
        {
            GivenWiley();
            Mocker.GetMock<IWileyTdm>().Setup(w => w.Headers()).Returns(new Dictionary<string, string> { { WileyTdm.TokenHeader, "test-wiley-token" } });
        }

        [Test]
        public void wiley_offer_should_be_fetched_with_the_token()
        {
            GivenWileyToken();
            GivenAnswer("%PDF-1.7 wiley paper");

            var item = WaitFor(Subject.Enqueue(_root, WileyTitle, WileyUrl, "W2303355851", true, useCrossrefLinks: true));

            item.Status.Should().Be(DownloadItemStatus.Completed);
            Mocker.GetMock<ISafeHttpClient>()
                .Verify(c => c.DownloadAsync(WileyUrl, It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<HttpPolicy>(), It.Is<IReadOnlyDictionary<string, string>>(h => h[WileyTdm.TokenHeader] == "test-wiley-token"), It.IsAny<CancellationToken>()), Times.Once());
        }

        [Test]
        public void wiley_offer_refused_should_say_why_and_try_nothing_else()
        {
            GivenWileyToken();
            GivenCachedCopy();
            _answers.Enqueue(_ => throw new SafeDownloadException(WileyTdm.Host, "api.wiley.com answered 403 Forbidden", false) { StatusCode = 403 });

            var item = WaitFor(Subject.Enqueue(_root, WileyTitle, WileyUrl, "W2303355851", true, useCrossrefLinks: true));

            item.Status.Should().Be(DownloadItemStatus.Failed);
            item.Message.Should().Be("Wiley refused this paper (403): this network has no access to it. Remove it from the blocklist to try again from a network with access.");
            Mocker.GetMock<IPmcCloud>().Verify(c => c.FindPmcId(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<ICrossrefTextMining>().Verify(c => c.FindPdf(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IOpenAlexCachedCopy>().Verify(c => c.Find(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void wiley_offer_without_a_token_should_say_so()
        {
            GivenWiley();

            var item = WaitFor(Subject.Enqueue(_root, WileyTitle, WileyUrl, "W2303355851"));

            item.Message.Should().Be("No Wiley TDM token is set in Settings > Metadata");
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
