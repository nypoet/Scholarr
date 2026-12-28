using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles;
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
