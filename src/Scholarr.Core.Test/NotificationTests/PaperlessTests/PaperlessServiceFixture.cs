using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Notifications.Paperless;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.NotificationTests.PaperlessTests
{
    [TestFixture]
    public class PaperlessServiceFixture : CoreTest<PaperlessService>
    {
        private PaperlessSettings _settings;
        private Work _work;
        private WorkFile _file;
        private CslItem _paper;
        private List<PaperlessDocument> _documents;
        private List<PaperlessUpload> _uploads;

        private Mock<IPaperlessProxy> Proxy => Mocker.GetMock<IPaperlessProxy>();

        [SetUp]
        public void Setup()
        {
            var path = Path.Combine(TempFolder, "paper.pdf");
            File.WriteAllText(path, "%PDF-1.4 abc");

            _settings = new PaperlessSettings { BaseUrl = "http://paperless:8000/", ApiKey = "key" };
            _work = new Work { Id = 5, Title = "Bluetooth", ReleaseDate = new DateTime(2018, 7, 19), ResearcherMetadata = new ResearcherMetadata { Name = "Thaier Hayajneh" } };
            _file = new WorkFile { Id = 7, Path = path };
            _paper = new CslItem { Title = "Bluetooth", Doi = "10.3390/jsan7030028", ContainerTitle = "Journal of Sensor and Actuator Networks", Author = new List<CslName> { new () { Given = "Angela M.", Family = "Lonzetta" } } };
            _documents = new List<PaperlessDocument>();
            _uploads = new List<PaperlessUpload>();

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(5)).Returns(() => new List<WorkFile> { _file });

            var documents = Mocker.GetMock<IPaperlessDocumentRepository>();
            Mocker.GetMock<IDiskProvider>().Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns((string p) => File.OpenRead(p));
            Mocker.GetMock<ICitationExportService>().Setup(c => c.ExportByWork(It.IsAny<List<int>>())).Returns(() => new Dictionary<int, CslItem> { [5] = _paper });

            documents.Setup(d => d.FindByWork(It.IsAny<int>(), It.IsAny<int>())).Returns((int n, int w) => _documents.Where(d => d.NotificationId == n && d.WorkId == w).ToList());
            documents.Setup(d => d.FindByNotification(It.IsAny<int>())).Returns((int n) => _documents.Where(d => d.NotificationId == n).ToList());
            documents.Setup(d => d.Upsert(It.IsAny<PaperlessDocument>())).Returns((PaperlessDocument document) =>
            {
                if (!_documents.Contains(document))
                {
                    _documents.Add(document);
                }

                return document;
            });

            Proxy.Setup(p => p.FindOrAdd(_settings, "correspondents", It.IsAny<string>())).Returns(11);
            Proxy.Setup(p => p.FindOrAdd(_settings, "document_types", It.IsAny<string>())).Returns(12);
            Proxy.Setup(p => p.FindOrAdd(_settings, "tags", It.IsAny<string>())).Returns(13);
            Proxy.Setup(p => p.FindOrAddField(_settings, "DOI")).Returns((14, "url"));
            Proxy.Setup(p => p.Upload(_settings, It.IsAny<PaperlessUpload>())).Returns((PaperlessSettings _, PaperlessUpload upload) =>
            {
                _uploads.Add(upload);

                return "task1";
            });
            Proxy.Setup(p => p.Exists(_settings, It.IsAny<int>())).Returns(true);
            Proxy.Setup(p => p.FindByChecksum(_settings, It.IsAny<string[]>())).Returns((int?)null);
        }

        private PaperlessResult Send() => Subject.Send(_settings, 1, _work, _file);

        private void GivenTask(PaperlessTask task) => Proxy.Setup(p => p.GetTask(_settings, "task1")).Returns(task);

        [Test]
        public void should_send_the_details_and_remember_the_task()
        {
            Send().Should().Be(PaperlessResult.Sent);

            _uploads.Single().FileName.Should().Be("paper.pdf");
            _uploads.Single().Title.Should().Be("Bluetooth");
            _uploads.Single().Date.Should().Be(new DateTime(2018, 7, 19));
            _uploads.Single().Correspondent.Should().Be(11);
            _uploads.Single().DocumentType.Should().Be(12);
            _uploads.Single().Tag.Should().BeNull();
            _uploads.Single().Fields[14].Should().Be("https://doi.org/10.3390/jsan7030028");

            var document = _documents.Single();
            document.WorkFileId.Should().Be(7);
            document.TaskId.Should().Be("task1");
            document.DocumentId.Should().BeNull();
            document.Server.Should().Be("http://paperless:8000");
        }

        [TestCase(PaperlessFiledUnder.Journal, "Journal of Sensor and Actuator Networks")]
        [TestCase(PaperlessFiledUnder.FirstAuthor, "Angela M. Lonzetta")]
        [TestCase(PaperlessFiledUnder.Researcher, "Thaier Hayajneh")]
        public void should_file_under(PaperlessFiledUnder filedUnder, string name)
        {
            _settings.FiledUnder = (int)filedUnder;

            Send();

            Proxy.Verify(p => p.FindOrAdd(_settings, "correspondents", name), Times.Once());
        }

        [Test]
        public void should_file_under_nobody()
        {
            _settings.FiledUnder = (int)PaperlessFiledUnder.Nobody;

            Send();

            _uploads.Single().Correspondent.Should().BeNull();
        }

        [Test]
        public void should_give_the_tag()
        {
            _settings.DocumentTag = "scholarr";

            Send();

            _uploads.Single().Tag.Should().Be(13);
        }

        [Test]
        public void should_use_a_doi_field_with_text()
        {
            Proxy.Setup(p => p.FindOrAddField(_settings, "DOI")).Returns((14, "string"));

            Send();

            _uploads.Single().Fields[14].Should().Be("10.3390/jsan7030028");
        }

        [Test]
        public void should_leave_a_doi_field_of_another_kind_empty()
        {
            Proxy.Setup(p => p.FindOrAddField(_settings, "DOI")).Returns((14, "integer"));

            Send();

            _uploads.Single().Fields.Should().BeEmpty();
        }

        [Test]
        public void should_not_make_a_doi_field_without_a_doi()
        {
            _paper.Doi = null;

            Send();

            Proxy.Verify(p => p.FindOrAddField(_settings, "DOI"), Times.Never());
        }

        [Test]
        public void should_shorten_a_long_title()
        {
            _paper.Title = new string('a', 200);

            Send();

            _uploads.Single().Title.Should().HaveLength(127);
            _uploads.Single().Title.Should().EndWith("…");
        }

        [Test]
        public void should_not_send_again_while_paperless_reads_the_file()
        {
            GivenTask(new PaperlessTask { IsDone = false });

            Send();

            Send().Should().Be(PaperlessResult.AlreadyThere);
            _uploads.Should().HaveCount(1);
        }

        [Test]
        public void should_not_send_again_what_is_there()
        {
            GivenTask(new PaperlessTask { IsDone = true, DocumentId = 42 });

            Send();

            Send().Should().Be(PaperlessResult.AlreadyThere);
            _uploads.Should().HaveCount(1);

            var document = _documents.Single();
            document.DocumentId.Should().Be(42);
            document.TaskId.Should().BeNull();
        }

        [Test]
        public void should_send_again_what_was_deleted_there()
        {
            GivenTask(new PaperlessTask { IsDone = true, DocumentId = 42 });
            Proxy.Setup(p => p.Exists(_settings, 42)).Returns(false);

            Send();

            Send().Should().Be(PaperlessResult.Sent);
            _uploads.Should().HaveCount(2);
            _documents.Should().HaveCount(1);
        }

        [Test]
        public void should_send_again_what_paperless_could_not_read()
        {
            GivenTask(new PaperlessTask { IsDone = true, DocumentId = null, Message = "broken" });

            Send();

            Send().Should().Be(PaperlessResult.Sent);

            ExceptionVerification.ExpectedWarns(1);
        }

        private void GivenBetterPdf(bool hasVersions = true)
        {
            GivenTask(new PaperlessTask { IsDone = true, DocumentId = 42 });
            Send();
            _file = new WorkFile { Id = 8, Path = _file.Path, Quality = new QualityModel(Quality.PublishedPDF) };
            Proxy.Setup(p => p.HasVersions(_settings)).Returns(hasVersions);
            Proxy.Setup(p => p.UploadVersion(_settings, 42, "paper.pdf", It.IsAny<byte[]>(), Quality.PublishedPDF.Name)).Returns("task2");
        }

        [Test]
        public void should_add_a_better_pdf_as_a_version()
        {
            GivenBetterPdf();

            Send().Should().Be(PaperlessResult.Updated);

            // The task gives the ID of the version, but the document keeps its own
            Proxy.Setup(p => p.GetTask(_settings, "task2")).Returns(new PaperlessTask { IsDone = true, DocumentId = 43 });
            Send().Should().Be(PaperlessResult.AlreadyThere);

            _uploads.Should().HaveCount(1);
            _documents.Single().Should().BeEquivalentTo(new { WorkFileId = 8, DocumentId = 42, TaskId = (string)null });
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_send_a_version_again_that_failed_or_was_forgotten(bool failed)
        {
            GivenBetterPdf();
            Send();
            Proxy.Setup(p => p.GetTask(_settings, "task2")).Returns(failed ? new PaperlessTask { IsDone = true, Message = "broken" } : null);
            Subject.CheckTasks(_settings, 1);

            Send().Should().Be(PaperlessResult.Updated);

            _documents.Single().DocumentId.Should().Be(42);
            ExceptionVerification.ExpectedWarns(failed ? 1 : 0);
        }

        [Test]
        public void should_not_guess_which_of_two_pdfs_was_replaced()
        {
            GivenBetterPdf();
            _documents.Add(new PaperlessDocument { Id = 2, NotificationId = 1, WorkId = 5, WorkFileId = 6, DocumentId = 41, Server = "http://paperless:8000" });

            Send().Should().Be(PaperlessResult.Sent);

            _documents.Should().HaveCount(3);
        }

        [Test]
        public void should_keep_the_earlier_pdf_in_an_older_paperless()
        {
            GivenBetterPdf(false);

            Send().Should().Be(PaperlessResult.AlreadyThere);

            _uploads.Should().HaveCount(1);
            _documents.Single().WorkFileId.Should().Be(7);
        }

        [Test]
        public void should_not_send_a_version_while_paperless_reads_the_earlier_pdf()
        {
            GivenBetterPdf();
            GivenTask(new PaperlessTask { IsDone = false });

            Assert.Throws<PaperlessException>(() => Send());

            _uploads.Should().HaveCount(1);
        }

        [Test]
        public void should_add_a_better_pdf_as_a_document_when_the_earlier_was_deleted_there()
        {
            GivenBetterPdf();
            Proxy.Setup(p => p.Exists(_settings, 42)).Returns(false);

            Send().Should().Be(PaperlessResult.Sent);

            _uploads.Should().HaveCount(2);
            _documents.Single().WorkFileId.Should().Be(8);
        }

        [Test]
        public void should_add_a_second_pdf_of_the_paper_as_its_own_document()
        {
            GivenBetterPdf();
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(5)).Returns(new List<WorkFile> { new () { Id = 7 }, _file });

            Send().Should().Be(PaperlessResult.Sent);

            _documents.Should().HaveCount(2);
        }

        [Test]
        public void should_recognise_a_file_that_was_there_before()
        {
            Proxy.Setup(p => p.FindByChecksum(_settings, It.IsAny<string[]>())).Returns(99);

            Send().Should().Be(PaperlessResult.AlreadyThere);
            _uploads.Should().BeEmpty();
            _documents.Single().DocumentId.Should().Be(99);
        }

        [Test]
        public void should_look_for_both_checksums()
        {
            var content = File.ReadAllBytes(_file.Path);
            var sha256 = Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
            var md5 = Convert.ToHexString(MD5.HashData(content)).ToLowerInvariant();

            Send();

            Proxy.Verify(p => p.FindByChecksum(_settings, sha256, md5), Times.Once());
        }

        [Test]
        public void should_send_to_another_server()
        {
            Send();

            _settings.BaseUrl = "http://other:8000/";

            Send();

            _uploads.Should().HaveCount(2);
            _documents.Should().HaveCount(2);
        }

        [Test]
        public void should_learn_the_document_when_paperless_is_done()
        {
            GivenTask(new PaperlessTask { IsDone = true, DocumentId = 42 });
            Send();

            Subject.CheckTasks(_settings, 1);

            _documents.Single().DocumentId.Should().Be(42);
        }
    }
}
