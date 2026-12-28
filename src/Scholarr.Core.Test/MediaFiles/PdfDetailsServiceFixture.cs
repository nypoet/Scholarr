using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.MediaFiles.PdfDetails;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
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

        private void GivenDetails(string title)
        {
            var item = new CslItem { Title = title, Doi = "10.3390/jsan7030028" };
            Mocker.GetMock<ICitationExportService>().Setup(s => s.Export(new List<int> { 5 })).Returns(new List<CslItem> { item });
            Mocker.GetMock<ICitationExportService>().Setup(s => s.ExportByWork(new List<int> { 5 })).Returns(new Dictionary<int, CslItem> { { 5, item } });
        }

        private string Title()
        {
            return PdfDetailsWriter.Read(File.ReadAllBytes(_file.Path))[PdfDetailField.Title];
        }

        private void GivenWritten(string title, bool fillGapsOnly = false)
        {
            GivenLibrary();
            _file.WorkVersion.Value.WorkId = 5;
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetLinkedFiles()).Returns(new List<WorkFile> { _file, new () { Path = Path.Combine(TempFolder, "gone.pdf") } });
            GivenDetails(title);
            Subject.Execute(new WritePdfDetailsCommand { Files = new List<int> { 7 }, FillGapsOnly = fillGapsOnly });
        }

        [Test]
        public void should_update_a_pdf_when_its_details_changed()
        {
            GivenWritten("Blutooth");
            GivenDetails("Bluetooth");

            Subject.Execute(new UpdatePdfDetailsCommand());

            Title().Should().Be("Bluetooth");
            PdfDetailsWriter.Original(File.ReadAllBytes(_file.Path)).Should().Equal(_original);
            VerifyEventPublished<PdfDetailsWrittenEvent>(Times.Exactly(2));
        }

        [Test]
        public void should_not_touch_a_pdf_when_nothing_changed()
        {
            GivenWritten("Bluetooth");
            var old = new System.DateTime(2020, 1, 2, 3, 4, 5, System.DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(_file.Path, old);

            Subject.Execute(new UpdatePdfDetailsCommand());

            File.GetLastWriteTimeUtc(_file.Path).Should().Be(old);
            VerifyEventPublished<PdfDetailsWrittenEvent>(Times.Once());
        }

        [Test]
        public void should_update_a_pdf_the_way_it_was_written()
        {
            File.WriteAllBytes(_file.Path, TestPdfs.WithTable("/Info 4 0 R", "", "<< /Title (Its own title) >>"));
            GivenWritten("Blutooth", true);
            GivenDetails("Bluetooth");

            Subject.Execute(new UpdatePdfDetailsCommand());

            Title().Should().Be("Its own title");
            VerifyEventPublished<PdfDetailsWrittenEvent>(Times.Once());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_not_update_a_pdf_without_its_details_or_changed_by_another_program(bool wasWritten)
        {
            GivenWritten("Blutooth");
            File.WriteAllBytes(_file.Path, wasWritten ? File.ReadAllBytes(_file.Path).Concat(new byte[] { 37, 10 }).ToArray() : _original);
            var before = File.ReadAllBytes(_file.Path);
            GivenDetails("Bluetooth");

            Subject.Execute(new UpdatePdfDetailsCommand());

            File.ReadAllBytes(_file.Path).Should().Equal(before);
        }

        [Test]
        public void should_give_back_the_original()
        {
            GivenWritten("Bluetooth");

            var preview = Subject.PreviewRemoval(new List<int> { 5 }).Should().ContainSingle().Subject;
            preview.Skipped.Should().BeNull();
            preview.Changes.Should().ContainEquivalentOf(new { Field = PdfDetailField.Title, OldValue = "Bluetooth", NewValue = (string)null });

            Subject.Execute(new RemovePdfDetailsCommand { Files = new List<int> { 7 } });

            File.ReadAllBytes(_file.Path).Should().Equal(_original);
            _file.Size.Should().Be(_original.Length);
            Mocker.GetMock<IMediaFileService>().Verify(s => s.Update(_file), Times.Exactly(2));
            VerifyEventPublished<PdfDetailsRemovedEvent>(Times.Once());

            // There is nothing left to take out, and a refresh doesn't write it again
            Subject.PreviewRemoval(new List<int> { 5 }).Should().BeEmpty();
            Subject.Execute(new RemovePdfDetailsCommand { Files = new List<int> { 7 } });
            GivenDetails("Blue tooth");
            Subject.Execute(new UpdatePdfDetailsCommand());

            File.ReadAllBytes(_file.Path).Should().Equal(_original);
            VerifyEventPublished<PdfDetailsRemovedEvent>(Times.Once());
        }

        [TestCase(0)]
        [TestCase(20)]
        public void should_not_restore_a_file_that_another_program_changed(int at)
        {
            GivenWritten("Bluetooth");
            var changed = File.ReadAllBytes(_file.Path).ToList();
            changed.Insert(at == 0 ? changed.Count : at, 32);
            File.WriteAllBytes(_file.Path, changed.ToArray());

            Subject.PreviewRemoval(new List<int> { 5 }).Single().Skipped.Should().Be("another program has changed it since");
            Subject.Execute(new RemovePdfDetailsCommand { Files = new List<int> { 7 } });

            File.ReadAllBytes(_file.Path).Should().Equal(changed);
            VerifyEventNotPublished<PdfDetailsRemovedEvent>();
        }

        [Test]
        public void should_look_for_changes_after_a_refresh_only_when_asked_to()
        {
            void Ran(Command command, WritePdfDetails setting, Times times)
            {
                Mocker.GetMock<IManageCommandQueue>().Invocations.Clear();
                Mocker.GetMock<IConfigService>().SetupGet(c => c.WritePdfDetails).Returns(setting);
                Subject.Handle(new CommandExecutedEvent(new CommandModel { Body = command }));
                Mocker.GetMock<IManageCommandQueue>().Verify(q => q.Push(It.IsAny<UpdatePdfDetailsCommand>(), CommandPriority.Low, It.IsAny<CommandTrigger>()), times);
            }

            Ran(new RefreshWorkCommand(), WritePdfDetails.OnImport, Times.Never());
            Ran(new RefreshWorkCommand(), WritePdfDetails.OnImportAndChange, Times.Once());
            Ran(new UpdatePdfDetailsCommand(), WritePdfDetails.OnImportAndChange, Times.Never());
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
