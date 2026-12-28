using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.MediaFiles.PdfDetails;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;
using Scholarr.Test.Common.AutoMoq;

namespace Scholarr.Core.Test.MediaFiles
{
    [TestFixture]
    public class PdfDetailsServiceFixture : CoreTest<PdfDetailsService>
    {
        private byte[] _original;
        private WorkFile _file;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant(Mocker.Resolve<IDiskProvider>(FileSystemType.Actual));

            _original = TestPdfs.WithTable();
            _file = new WorkFile { Path = Path.Combine(TempFolder, "paper.PDF"), Size = _original.Length };
            File.WriteAllBytes(_file.Path, _original);

            Mocker.GetMock<IConfigService>().SetupGet(c => c.WritePdfDetails).Returns(WritePdfDetails.OnImport);
            Mocker.GetMock<ICitationExportService>().Setup(s => s.Export(new List<int> { 5 }))
                  .Returns(new List<CslItem> { new () { Title = "<i>Bluetooth</i>", Author = new List<CslName> { new () { Given = "Thaier S.", Family = "Hayajneh" } }, Issued = new CslDate { DateParts = new List<List<int>> { new () { 2018, 7, 9 } } }, Note = "arXiv:1807.00001" } });
        }

        private PaperDetails Write()
        {
            return Subject.WriteOnImport(_file, new Researcher(), new Work { Id = 5 });
        }

        [Test]
        public void should_write_the_details_and_note_the_new_size_and_date()
        {
            var modified = _file.Modified;

            Write().Should().BeEquivalentTo(new { Title = "Bluetooth", Authors = new[] { "Thaier S. Hayajneh" }, Date = "2018-07-09", ArxivId = "1807.00001" });

            var written = File.ReadAllBytes(_file.Path);
            PdfDetailsWriter.Original(written).Should().Equal(_original);
            _file.Size.Should().Be(written.Length);
            _file.Modified.Should().BeAfter(modified);
            Directory.GetFiles(TempFolder).Should().Equal(_file.Path);
        }

        private void GivenLibrary()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.WritePdfDetails).Returns(WritePdfDetails.Never);
            _file.Id = 7;
            _file.WorkVersion = new WorkVersion { Work = new Work { Id = 5 } };
            _file.Researcher = new Researcher();
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(5)).Returns(new List<WorkFile> { _file, new () { Path = "paper.epub" } });
            Mocker.GetMock<IMediaFileService>().Setup(s => s.Get(new List<int> { 7 })).Returns(new List<WorkFile> { _file });
        }

        [Test]
        public void should_show_what_would_change_without_changing_it()
        {
            _original = TestPdfs.WithTable("/Info 4 0 R", "", "<< /Title (Contents) /Author (Thaier S. Hayajneh) >>");
            File.WriteAllBytes(_file.Path, _original);
            GivenLibrary();

            var preview = Subject.Preview(new List<int> { 5, 5 }, false).Should().ContainSingle().Subject;

            preview.Should().BeEquivalentTo(new { WorkId = 5, WorkFileId = 7, _file.Path, Skipped = (string)null });
            preview.Changes.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Field = PdfDetailField.Title, OldValue = "Contents", NewValue = "Bluetooth" });
            File.ReadAllBytes(_file.Path).Should().Equal(_original);

            Subject.Preview(new List<int> { 5 }, true).Single().Changes.Should().BeEmpty();
        }

        [Test]
        public void should_say_why_a_file_would_be_left_alone()
        {
            File.WriteAllBytes(_file.Path, TestPdfs.WithTable("", "/Perms << >>"));
            GivenLibrary();

            Subject.Preview(new List<int> { 5 }, false).Single().Skipped.Should().Be("it is signed");

            File.Delete(_file.Path);
            Subject.Preview(new List<int> { 5 }, false).Single().Skipped.Should().Be("it can't be read");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_write_the_files_the_user_ticked_even_when_the_setting_is_off()
        {
            GivenLibrary();

            Subject.Execute(new WritePdfDetailsCommand { Files = new List<int> { 7 } });

            PdfDetailsWriter.Original(File.ReadAllBytes(_file.Path)).Should().Equal(_original);
            Mocker.GetMock<IMediaFileService>().Verify(s => s.Update(_file), Times.Once());
            VerifyEventPublished<PdfDetailsWrittenEvent>();

            // What the list promised is what was written
            Subject.Preview(new List<int> { 5 }, false).Should().BeEmpty();

            Subject.Execute(new WritePdfDetailsCommand { Files = new List<int> { 7 } });
            VerifyEventPublished<PdfDetailsWrittenEvent>(Times.Once());
        }

        [Test]
        public void should_do_nothing_when_it_is_off()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.WritePdfDetails).Returns(WritePdfDetails.Never);

            Write().Should().BeNull();
            File.ReadAllBytes(_file.Path).Should().Equal(_original);
        }

        [Test]
        public void should_leave_other_files_alone()
        {
            _file.Path = Path.ChangeExtension(_file.Path, ".epub");

            Write().Should().BeNull();
        }

        [Test]
        public void should_leave_a_signed_file_and_go_on()
        {
            _original = TestPdfs.WithTable("", "/Perms << >>");
            File.WriteAllBytes(_file.Path, _original);

            Write().Should().BeNull();
            File.ReadAllBytes(_file.Path).Should().Equal(_original);
        }

        [Test]
        public void should_leave_the_file_and_go_on_when_it_cannot_be_swapped()
        {
            Mocker.GetMock<IRootFolderWatchingService>().Setup(s => s.ReportFileSystemChangeBeginning(It.IsAny<string[]>())).Throws(new IOException("disk full"));

            Write().Should().BeNull();
            File.ReadAllBytes(_file.Path).Should().Equal(_original);
            Directory.GetFiles(TempFolder).Should().Equal(_file.Path);
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
