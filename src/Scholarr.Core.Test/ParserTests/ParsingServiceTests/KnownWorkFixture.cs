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
        private Researcher _researcher;
        private Work _work;
        private ParsedWorkInfo _parsed;

        [SetUp]
        public void Setup()
        {
            _researcher = new Researcher { Id = 3, ResearcherMetadataId = 30, Name = "Thaier S. Hayajneh" };
            _work = new Work { Id = 805, ResearcherMetadataId = 30, ForeignWorkId = "W2805383889", Title = "Healthcare Blockchain System Using Smart Contracts" };

            _parsed = new ParsedWorkInfo
            {
                ResearcherName = "T. Hayajneh",
                WorkTitle = "A title that matches nothing",
                ForeignWorkId = "W2805383889"
            };

            Mocker.GetMock<IWorkService>().Setup(s => s.FindById("W2805383889")).Returns(_work);
            Mocker.GetMock<IResearcherService>().Setup(s => s.GetResearcherByMetadataId(30)).Returns(_researcher);
        }

        [Test]
        public void map_should_find_the_work_and_its_researcher_by_id()
        {
            var remoteWork = Subject.Map(_parsed);

            remoteWork.Researcher.Should().Be(_researcher);
            remoteWork.Works.Should().Equal(_work);
            Mocker.GetMock<IResearcherService>().Verify(s => s.FindByName(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void map_should_use_the_searched_work_and_researcher()
        {
            var searched = new Work { Id = 805, ResearcherMetadataId = 30, ForeignWorkId = "W2805383889" };
            var criteria = new WorkSearchCriteria { Researcher = new Researcher { Id = 3, ResearcherMetadataId = 30 }, Works = new List<Work> { searched } };

            var remoteWork = Subject.Map(_parsed, criteria);

            remoteWork.Researcher.Should().BeSameAs(criteria.Researcher);
            remoteWork.Works.Should().ContainSingle().Which.Should().BeSameAs(searched);
        }

        [Test]
        public void get_works_should_find_a_pending_release_by_id()
        {
            Subject.GetWorks(_parsed, _researcher).Should().Equal(_work);
            Mocker.GetMock<IWorkService>().Verify(s => s.FindByTitle(It.IsAny<int>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void unknown_id_should_fall_back_to_the_title()
        {
            _parsed.ForeignWorkId = "W1";

            Subject.GetWorks(_parsed, _researcher).Should().BeEmpty();
            Mocker.GetMock<IWorkService>().Verify(s => s.FindByTitle(30, "A title that matches nothing"), Times.Once());
        }
    }
}
