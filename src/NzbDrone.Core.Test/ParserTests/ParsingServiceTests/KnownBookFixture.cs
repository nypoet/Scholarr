using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    // #64: a release that names its work by ID is matched by ID, never by title
    [TestFixture]
    public class KnownBookFixture : CoreTest<ParsingService>
    {
        private Author _author;
        private Book _work;
        private ParsedBookInfo _parsed;

        [SetUp]
        public void Setup()
        {
            _author = new Author { Id = 3, AuthorMetadataId = 30, Name = "Thaier S. Hayajneh" };
            _work = new Book { Id = 805, AuthorMetadataId = 30, ForeignBookId = "W2805383889", Title = "Healthcare Blockchain System Using Smart Contracts" };

            _parsed = new ParsedBookInfo
            {
                AuthorName = "T. Hayajneh",
                BookTitle = "A title that matches nothing",
                ForeignBookId = "W2805383889"
            };

            Mocker.GetMock<IBookService>().Setup(s => s.FindById("W2805383889")).Returns(_work);
            Mocker.GetMock<IAuthorService>().Setup(s => s.GetAuthorByMetadataId(30)).Returns(_author);
        }

        [Test]
        public void map_should_find_the_work_and_its_researcher_by_id()
        {
            var remoteBook = Subject.Map(_parsed);

            remoteBook.Author.Should().Be(_author);
            remoteBook.Books.Should().Equal(_work);
            Mocker.GetMock<IAuthorService>().Verify(s => s.FindByName(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void map_should_use_the_searched_work_and_researcher()
        {
            var searched = new Book { Id = 805, AuthorMetadataId = 30, ForeignBookId = "W2805383889" };
            var criteria = new BookSearchCriteria { Author = new Author { Id = 3, AuthorMetadataId = 30 }, Books = new List<Book> { searched } };

            var remoteBook = Subject.Map(_parsed, criteria);

            remoteBook.Author.Should().BeSameAs(criteria.Author);
            remoteBook.Books.Should().ContainSingle().Which.Should().BeSameAs(searched);
        }

        [Test]
        public void get_books_should_find_a_pending_release_by_id()
        {
            Subject.GetBooks(_parsed, _author).Should().Equal(_work);
            Mocker.GetMock<IBookService>().Verify(s => s.FindByTitle(It.IsAny<int>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void unknown_id_should_fall_back_to_the_title()
        {
            _parsed.ForeignBookId = "W1";

            Subject.GetBooks(_parsed, _author).Should().BeEmpty();
            Mocker.GetMock<IBookService>().Verify(s => s.FindByTitle(30, "A title that matches nothing"), Times.Once());
        }
    }
}
