using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.ParserTests.ParsingServiceTests
{
    // #64: a release that names its work by ID is matched by ID, never by title
    [TestFixture]
    public class KnownWorkFixture : CoreTest<ParsingService>
    {
        private Author _author;
        private Work _work;
        private ParsedWorkInfo _parsed;

        [SetUp]
        public void Setup()
        {
            _author = new Author { Id = 3, AuthorMetadataId = 30, Name = "Thaier S. Hayajneh" };
            _work = new Work { Id = 805, AuthorMetadataId = 30, ForeignBookId = "W2805383889", Title = "Healthcare Blockchain System Using Smart Contracts" };

            _parsed = new ParsedWorkInfo
            {
                AuthorName = "T. Hayajneh",
                BookTitle = "A title that matches nothing",
                ForeignBookId = "W2805383889"
            };

            Mocker.GetMock<IWorkService>().Setup(s => s.FindById("W2805383889")).Returns(_work);
            Mocker.GetMock<IAuthorService>().Setup(s => s.GetAuthorByMetadataId(30)).Returns(_author);
        }

        [Test]
        public void map_should_find_the_work_and_its_researcher_by_id()
        {
            var remoteWork = Subject.Map(_parsed);

            remoteWork.Author.Should().Be(_author);
            remoteWork.Books.Should().Equal(_work);
            Mocker.GetMock<IAuthorService>().Verify(s => s.FindByName(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void map_should_use_the_searched_work_and_researcher()
        {
            var searched = new Work { Id = 805, AuthorMetadataId = 30, ForeignBookId = "W2805383889" };
            var criteria = new WorkSearchCriteria { Author = new Author { Id = 3, AuthorMetadataId = 30 }, Books = new List<Work> { searched } };

            var remoteWork = Subject.Map(_parsed, criteria);

            remoteWork.Author.Should().BeSameAs(criteria.Author);
            remoteWork.Books.Should().ContainSingle().Which.Should().BeSameAs(searched);
        }

        [Test]
        public void get_works_should_find_a_pending_release_by_id()
        {
            Subject.GetWorks(_parsed, _author).Should().Equal(_work);
            Mocker.GetMock<IWorkService>().Verify(s => s.FindByTitle(It.IsAny<int>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void unknown_id_should_fall_back_to_the_title()
        {
            _parsed.ForeignBookId = "W1";

            Subject.GetWorks(_parsed, _author).Should().BeEmpty();
            Mocker.GetMock<IWorkService>().Verify(s => s.FindByTitle(30, "A title that matches nothing"), Times.Once());
        }
    }
}
