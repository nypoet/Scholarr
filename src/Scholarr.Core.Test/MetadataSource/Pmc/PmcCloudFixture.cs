using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http.Egress;
using Scholarr.Core.Books;
using Scholarr.Core.MetadataSource.Pmc;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.Pmc
{
    // #75: PMC copies from NIH's PMC Cloud Service, with Hayajneh's Sensors paper as the example
    [TestFixture]
    public class PmcCloudFixture : CoreTest<PmcCloud>
    {
        private const string Published = "Thaier S. Hayajneh - Extrinsic Calibration of Camera and 2D Laser Sensors without Overlap (2017) [Published Version, pmc.ncbi.nlm.nih.gov] PDF";
        private const string Accepted = "Thaier S. Hayajneh - Extrinsic Calibration of Camera and 2D Laser Sensors without Overlap (2017) [Accepted Manuscript, pmc.ncbi.nlm.nih.gov] PDF";
        private const string Md5 = "86e15db004e5c47fe17d9a69c6bfcee4";

        private Dictionary<string, string> _files;

        [SetUp]
        public void Setup()
        {
            _files = new Dictionary<string, string>();

            Mocker.GetMock<ISafeHttpClient>()
                .Setup(c => c.DownloadAsync(It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
                .Returns<string, Stream, long, CancellationToken>(async (url, target, max, token) =>
                {
                    if (!_files.TryGetValue(url, out var body))
                    {
                        throw new SafeDownloadException("pmc-oa-opendata.s3.amazonaws.com", "pmc-oa-opendata.s3.amazonaws.com answered 403 Forbidden", false) { StatusCode = 403 };
                    }

                    var bytes = Encoding.UTF8.GetBytes(body);
                    await target.WriteAsync(bytes);

                    return new SafeDownload { Length = bytes.Length };
                });
        }

        private void GivenVersions(params int[] versions)
        {
            var prefixes = new StringBuilder();

            foreach (var v in versions)
            {
                prefixes.Append($"<CommonPrefixes><Prefix>PMC5677002.{v}/</Prefix></CommonPrefixes>");
            }

            _files[$"{PmcCloud.Bucket}/?list-type=2&prefix=PMC5677002.&delimiter=/"] =
                $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><ListBucketResult xmlns=\"http://s3.amazonaws.com/doc/2006-03-01/\"><Prefix>PMC5677002.</Prefix>{prefixes}</ListBucketResult>";
        }

        private void GivenRecord(int version, bool manuscript = false, bool pdf = true)
        {
            var pdfUrl = pdf ? $"\"s3://pmc-oa-opendata/PMC5677002.{version}/PMC5677002.{version}.pdf?md5={Md5}\"" : "null";

            _files[$"{PmcCloud.Bucket}/PMC5677002.{version}/PMC5677002.{version}.json"] =
                $"{{\"pmcid\": \"PMC5677002\", \"version\": {version}, \"is_manuscript\": {manuscript.ToString().ToLowerInvariant()}, \"pdf_url\": {pdfUrl}}}";
        }

        private PmcPdf Find(string title = Published)
        {
            return Subject.FindPdfAsync("PMC5677002", title, CancellationToken.None).GetAwaiter().GetResult();
        }

        private string Refusal(string title = Published)
        {
            Func<Task> find = () => Subject.FindPdfAsync("PMC5677002", title, CancellationToken.None);

            return find.Should().ThrowAsync<SafeDownloadException>().GetAwaiter().GetResult().Which.Message;
        }

        [TestCase("https://pmc.ncbi.nlm.nih.gov/articles/PMC5677002/pdf/", "PMC5677002")]
        [TestCase("https://pmc.ncbi.nlm.nih.gov/articles/PMC10676348/pdf/454_2022_Article_426.pdf", "PMC10676348")]
        [TestCase("https://www.ncbi.nlm.nih.gov/pmc/articles/PMC4850938", "PMC4850938")]
        [TestCase("https://europepmc.org/articles/pmc4850938?pdf=render", "PMC4850938")]
        [TestCase("https://www.mdpi.com/1424-8220/16/4/424/pdf", null)]
        [TestCase("https://pmc.ncbi.nlm.nih.gov.evil.example/articles/PMC1/", null)]
        [TestCase(null, null)]
        public void should_read_the_pmc_id_from_a_link(string url, string expected)
        {
            PmcCloud.PmcId(url).Should().Be(expected);
        }

        [Test]
        public void should_find_the_newest_versions_pdf()
        {
            GivenVersions(1, 2, 10);
            GivenRecord(10);

            var pdf = Find();

            pdf.Url.Should().Be("https://pmc-oa-opendata.s3.amazonaws.com/PMC5677002.10/PMC5677002.10.pdf");
            pdf.Md5.Should().Be(Md5);
        }

        [Test]
        public void should_refuse_an_article_the_cloud_does_not_hold()
        {
            GivenVersions();

            Refusal().Should().Be("PMC's cloud service has no copy of PMC5677002");
        }

        [Test]
        public void should_refuse_a_record_without_a_pdf()
        {
            GivenVersions(1);
            GivenRecord(1, pdf: false);

            Refusal().Should().Be("PMC's cloud service has no PDF of PMC5677002");
        }

        [Test]
        public void should_refuse_a_manuscript_for_a_published_release()
        {
            GivenVersions(1);
            GivenRecord(1, manuscript: true);

            Refusal().Should().Be("PMC's copy of PMC5677002 is the accepted manuscript, not the release's version");
        }

        [Test]
        public void should_accept_a_manuscript_for_an_accepted_release()
        {
            GivenVersions(1);
            GivenRecord(1, manuscript: true);

            Find(Accepted).Md5.Should().Be(Md5);
        }

        [Test]
        public void should_find_the_works_open_pmc_copy_of_the_same_version()
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.FindById("W2310266561")).Returns(new Work { Id = 7 });
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(7)).Returns(new List<WorkVersion>
            {
                new () { IsOpenAccess = true, VersionType = VersionType.Published, PdfUrl = "https://www.mdpi.com/1424-8220/16/4/424/pdf" },
                new () { IsOpenAccess = false, VersionType = VersionType.Published, Links = new List<Links> { new () { Url = "https://pubmed.ncbi.nlm.nih.gov/27023540" } } },
                new () { IsOpenAccess = true, VersionType = VersionType.Published, PdfUrl = "https://pmc.ncbi.nlm.nih.gov/articles/PMC4850938/pdf/" }
            });

            Subject.FindPmcId("W2310266561", Published).Should().Be("PMC4850938");
            Subject.FindPmcId("W2310266561", Accepted).Should().BeNull();
            Subject.FindPmcId("W1", Published).Should().BeNull();
        }
    }
}
