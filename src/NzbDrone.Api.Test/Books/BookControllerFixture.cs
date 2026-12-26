using System.Collections.Generic;
using FluentValidation;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Test.Common;
using Readarr.Api.V1.Books;

namespace NzbDrone.Api.Test.Books
{
    [TestFixture]
    public class BookControllerFixture : TestBase<BookController>
    {
        private static BookResource GivenWork(int authorId)
        {
            return new BookResource { Id = 11, AuthorId = authorId, Editions = new List<EditionResource>() };
        }

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IBookService>().Setup(s => s.GetBook(11)).Returns(new Book { Id = 11 });
        }

        [TestCase(2, 1)]
        [TestCase(0, 0)]
        public void saving_a_work_should_file_it_under_the_researcher_when_one_is_given(int authorId, int moves)
        {
            Subject.UpdateBook(GivenWork(authorId));

            Mocker.GetMock<IHandOverSharedWorks>().Verify(s => s.MoveTo(11, authorId), Times.Exactly(moves));
            Mocker.GetMock<IBookService>().Verify(s => s.UpdateBook(It.IsAny<Book>()), Times.Once());
        }

        [Test]
        public void saving_without_versions_should_keep_the_stored_ones()
        {
            var stored = new List<Edition> { new Edition { Id = 7 } };
            Mocker.GetMock<IBookService>().Setup(s => s.GetBook(11)).Returns(new Book { Id = 11, Editions = stored });

            Subject.UpdateBook(new BookResource { Id = 11, Monitored = true });

            Mocker.GetMock<IBookService>().Verify(s => s.UpdateBook(It.Is<Book>(b => b.Monitored)), Times.Once());
            Mocker.GetMock<IEditionService>().Verify(s => s.UpdateMany(stored), Times.Once());
        }

        [Test]
        public void a_refused_move_should_save_nothing()
        {
            Mocker.GetMock<IHandOverSharedWorks>().Setup(s => s.MoveTo(11, 2)).Throws(new ValidationException("refused"));

            Assert.Throws<ValidationException>(() => Subject.UpdateBook(GivenWork(2)));

            Mocker.GetMock<IBookService>().Verify(s => s.UpdateBook(It.IsAny<Book>()), Times.Never());
        }
    }
}
