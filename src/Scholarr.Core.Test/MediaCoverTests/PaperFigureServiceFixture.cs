using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class PaperFigureServiceFixture : CoreTest<PaperFigureService>
    {
        private readonly DateTime _added = new (2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        private BookFile _pdf;
        private List<BookFile> _files;
        private long _saved;

        [SetUp]
        public void Setup()
        {
            _saved = -1;
            _pdf = new BookFile { Path = "/library/paper.pdf".AsOsAgnostic(), DateAdded = _added, Edition = new Edition { BookId = 4 } };
            _files = new List<BookFile> { _pdf };

            Mocker.SetConstant<IAppFolderInfo>(new AppFolderInfo(Mocker.Resolve<IStartupContext>()));
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ShowFiguresOnCards).Returns(true);
            Mocker.GetMock<IMediaFileService>().Setup(m => m.GetFilesByBook(4)).Returns(() => _files);
            Mocker.GetMock<IMediaFileService>().Setup(m => m.GetFilesByAuthor(2)).Returns(() => _files);
            Mocker.GetMock<IPaperFigureReader>().Setup(r => r.Read(_pdf.Path)).Returns(new byte[] { 1, 2, 3 });

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(_pdf.Path)).Returns(true);
            Mocker.GetMock<IDiskProvider>()
                .Setup(d => d.SaveStream(It.IsAny<Stream>(), It.Is<string>(p => p.EndsWith(Path.Combine("Books", "4", "figure.jpg")))))
                .Callback<Stream, string>((s, _) => _saved = s.Length);
        }

        private void GivenFigureFrom(DateTime date)
        {
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(It.Is<string>(p => p.EndsWith("figure.jpg")))).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileGetLastWrite(It.Is<string>(p => p.EndsWith("figure.jpg")))).Returns(date);
        }

        private void Refresh()
        {
            Subject.HandleAsync(new AuthorRefreshCompleteEvent(new Author { Id = 2 }));
        }

        private void VerifyNothingRead()
        {
            Mocker.GetMock<IPaperFigureReader>().Verify(r => r.Read(It.IsAny<string>()), Times.Never());
            _saved.Should().Be(-1);
        }

        private void VerifyUpdated(Times times)
        {
            Mocker.GetMock<IEventAggregator>().Verify(e => e.PublishEvent(It.IsAny<PaperFigureUpdatedEvent>()), times);
        }

        [Test]
        public void should_save_the_figure_of_an_imported_paper()
        {
            Subject.HandleAsync(new TrackImportedEvent(new LocalBook { Book = new Book { Id = 4 } }, _pdf, new List<BookFile>(), true, null));

            _saved.Should().Be(3);
            VerifyUpdated(Times.Once());
        }

        [Test]
        public void a_refresh_should_add_missing_figures()
        {
            Refresh();

            _saved.Should().Be(3);
        }

        [Test]
        public void a_refresh_should_not_read_a_pdf_again()
        {
            GivenFigureFrom(_added.AddMinutes(1));

            Refresh();

            VerifyNothingRead();
            VerifyUpdated(Times.Never());
        }

        [Test]
        public void a_replaced_pdf_should_be_read_again()
        {
            GivenFigureFrom(_added.AddMinutes(-1));

            Refresh();

            _saved.Should().Be(3);
        }

        [Test]
        public void a_pdf_without_a_figure_should_leave_an_empty_file()
        {
            Mocker.GetMock<IPaperFigureReader>().Setup(r => r.Read(_pdf.Path)).Returns((byte[])null);

            Refresh();

            _saved.Should().Be(0);
        }

        [Test]
        public void should_do_nothing_when_switched_off()
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.ShowFiguresOnCards).Returns(false);

            Refresh();

            VerifyNothingRead();
        }

        [Test]
        public void should_not_read_other_files()
        {
            _pdf.Path = "/library/paper.epub".AsOsAgnostic();

            Refresh();

            VerifyNothingRead();
        }

        [Test]
        public void should_remove_the_figure_with_the_last_pdf()
        {
            GivenFigureFrom(_added.AddMinutes(1));
            _files.Clear();

            Subject.HandleAsync(new BookFileDeletedEvent(_pdf, DeleteMediaFileReason.Manual));

            Mocker.GetMock<IDiskProvider>().Verify(d => d.DeleteFile(It.Is<string>(p => p.EndsWith("figure.jpg"))), Times.Once());
            VerifyUpdated(Times.Once());
        }

        [Test]
        public void an_error_should_not_get_out()
        {
            Mocker.GetMock<IDiskProvider>().Setup(d => d.SaveStream(It.IsAny<Stream>(), It.IsAny<string>())).Throws(new IOException("disk full"));

            Assert.DoesNotThrow(Refresh);

            VerifyUpdated(Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
