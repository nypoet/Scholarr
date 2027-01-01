using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using FluentAssertions;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Notifications.Paperless;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.NotificationTests.PaperlessTests
{
    // Against a real Paperless-ngx, which .github/workflows/paperless.yml starts
    [TestFixture]
    [Category("IntegrationTest")]
    public class RealPaperlessFixture : CoreTest<PaperlessService>
    {
        private readonly string _address = Environment.GetEnvironmentVariable("PAPERLESS_TEST_URL");
        private readonly List<PaperlessDocument> _documents = new ();
        private PaperlessSettings _settings;
        private Work _work;
        private WorkFile _file;

        [SetUp]
        public void Setup()
        {
            if (string.IsNullOrEmpty(_address))
            {
                Assert.Ignore("PAPERLESS_TEST_URL is not set");
            }

            UseRealHttp();
            Mocker.SetConstant<IPaperlessProxy>(Mocker.Resolve<PaperlessProxy>());

            _documents.Clear();
            _settings = new PaperlessSettings { BaseUrl = _address, ApiKey = Environment.GetEnvironmentVariable("PAPERLESS_TEST_TOKEN"), DocumentTag = "scholarr" };
            _work = new Work { Id = 5, Title = "Bluetooth", ReleaseDate = new DateTime(2018, 7, 19) };
            _file = new WorkFile { Id = 7, Path = Path.Combine(TempFolder, "paper.pdf") };

            // A new text each time, so that Paperless hasn't seen the file
            File.WriteAllBytes(_file.Path, Pdf("Security of Bluetooth " + Guid.NewGuid()));

            var paper = new CslItem { Title = "Security Vulnerabilities in Bluetooth Technology", Doi = "10.3390/jsan7030028", ContainerTitle = "Journal of Sensor and Actuator Networks" };

            Mocker.GetMock<ICitationExportService>().Setup(s => s.ExportByWork(It.IsAny<List<int>>())).Returns(new Dictionary<int, CslItem> { [5] = paper });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(5)).Returns(new List<WorkFile> { _file });
            Mocker.GetMock<IDiskProvider>().Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns<string>(p => File.OpenRead(p));
            Mocker.GetMock<IPaperlessDocumentRepository>().Setup(r => r.FindByWork(1, 5)).Returns(() => _documents.ToList());
            Mocker.GetMock<IPaperlessDocumentRepository>().Setup(r => r.FindByNotification(1)).Returns(() => _documents.ToList());
            Mocker.GetMock<IPaperlessDocumentRepository>().Setup(r => r.Upsert(It.IsAny<PaperlessDocument>())).Returns<PaperlessDocument>(d =>
            {
                _documents.Remove(d);
                _documents.Add(d);

                return d;
            });
        }

        // The smallest file that is a PDF with text in it
        private static byte[] Pdf(string text)
        {
            var content = $"BT /F1 14 Tf 72 700 Td ({text}) Tj ET";
            var objects = new[]
            {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
                $"<< /Length {content.Length} >>\nstream\n{content}\nendstream",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
            };

            var pdf = new StringBuilder("%PDF-1.4\n");
            var places = new List<int>();

            for (var i = 0; i < objects.Length; i++)
            {
                places.Add(pdf.Length);
                pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
            }

            var start = pdf.Length;
            pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
            places.ForEach(p => pdf.Append($"{p:D10} 00000 n \n"));
            pdf.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n");

            return Encoding.ASCII.GetBytes(pdf.ToString());
        }

        private JObject Get(string path)
        {
            var request = new HttpRequestBuilder(_address).Resource("api/" + path).SetHeader("Authorization", "Token " + _settings.ApiKey).Accept(HttpAccept.Json).Build();

            return JObject.Parse(Mocker.Resolve<IHttpClient>().Execute(request).Content);
        }

        private int WaitForDocument()
        {
            for (var i = 0; i < 90 && _documents.Single().TaskId != null; i++)
            {
                Thread.Sleep(1000);
                Subject.CheckTasks(_settings, 1);
            }

            return _documents.Single().DocumentId.Value;
        }

        [Test]
        public void should_send_a_pdf_once_with_its_details()
        {
            Subject.Send(_settings, 1, _work, _file).Should().Be(PaperlessResult.Sent);

            var id = WaitForDocument();
            var document = Get($"documents/{id}/");

            document.Value<string>("title").Should().Be("Security Vulnerabilities in Bluetooth Technology");
            document["created"].ToString(Newtonsoft.Json.Formatting.None).Should().Contain("2018-07-19");
            document["custom_fields"].Single().Value<string>("value").Should().Be("https://doi.org/10.3390/jsan7030028");
            document["tags"].Should().ContainSingle();
            Get($"correspondents/{document["correspondent"]}/").Value<string>("name").Should().Be("Journal of Sensor and Actuator Networks");
            Get($"document_types/{document["document_type"]}/").Value<string>("name").Should().Be("Paper");

            Subject.Send(_settings, 1, _work, _file).Should().Be(PaperlessResult.AlreadyThere);

            // Also when Scholarr has forgotten it, by the file itself
            _documents.Clear();
            Subject.Send(_settings, 1, _work, _file).Should().Be(PaperlessResult.AlreadyThere);
            _documents.Single().DocumentId.Should().Be(id);
        }

        [Test]
        public void should_add_a_better_pdf_as_a_version()
        {
            Subject.Send(_settings, 1, _work, _file);
            var id = WaitForDocument();

            var better = new WorkFile { Id = 8, Path = Path.Combine(TempFolder, "better.pdf"), Quality = new QualityModel(Quality.PublishedPDF) };
            File.WriteAllBytes(better.Path, Pdf("Published " + Guid.NewGuid()));
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(5)).Returns(new List<WorkFile> { better });

            var hasVersions = Mocker.Resolve<IPaperlessProxy>().HasVersions(_settings);
            hasVersions.Should().Be(Environment.GetEnvironmentVariable("PAPERLESS_TEST_VERSION") == "latest");

            Subject.Send(_settings, 1, _work, better).Should().Be(hasVersions ? PaperlessResult.Updated : PaperlessResult.AlreadyThere);
            WaitForDocument().Should().Be(id);

            if (hasVersions)
            {
                var versions = Get($"documents/{id}/")["versions"];
                versions.Should().HaveCount(2);
                versions.Select(v => v.Value<string>("version_label")).Should().Contain(Quality.PublishedPDF.Name);
                Subject.Send(_settings, 1, _work, better).Should().Be(PaperlessResult.AlreadyThere);
            }
        }

        [Test]
        public void should_pass_the_test_and_explain_a_wrong_token()
        {
            var connection = Mocker.Resolve<Notifications.Paperless.Paperless>();
            connection.Definition = new Notifications.NotificationDefinition { Id = 1, Settings = _settings };

            connection.Test().Errors.Should().BeEmpty();

            _settings.ApiKey = "wrong";
            connection.Test().Errors.Single().ErrorMessage.Should().Contain("refused the API token");
        }
    }
}
