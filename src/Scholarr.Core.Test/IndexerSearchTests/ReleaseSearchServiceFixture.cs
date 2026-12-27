using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Indexers;
using Scholarr.Core.IndexerSearch;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.IndexerSearchTests
{
        public class ReleaseSearchServiceFixture : CoreTest<ReleaseSearchService>
    {
        private Mock<IIndexer> _mockIndexer;
        private Researcher _researcher;
        private Work _firstWork;

        [SetUp]
        public void SetUp()
        {
            _mockIndexer = Mocker.GetMock<IIndexer>();
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition { Id = 1 });
            _mockIndexer.SetupGet(s => s.SupportsSearch).Returns(true);

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(s => s.AutomaticSearchEnabled(true))
                  .Returns(new List<IIndexer> { _mockIndexer.Object });

            Mocker.GetMock<IMakeDownloadDecision>()
                .Setup(s => s.GetSearchDecision(It.IsAny<List<Parser.Model.ReleaseInfo>>(), It.IsAny<SearchCriteriaBase>()))
                .Returns(new List<DownloadDecision>());

            _researcher = Builder<Researcher>.CreateNew()
                .With(v => v.Monitored = true)
                .Build();

            _firstWork = Builder<Work>.CreateNew()
                .With(e => e.Researcher = _researcher)
                .Build();

            var workVersion = Builder<WorkVersion>.CreateNew()
                .With(e => e.Work = _firstWork)
                .With(e => e.Monitored = true)
                .Build();

            _firstWork.Versions = new List<WorkVersion> { workVersion };

            Mocker.GetMock<IResearcherService>()
                .Setup(v => v.GetResearcher(_researcher.Id))
                .Returns(_researcher);
        }

        private List<SearchCriteriaBase> WatchForSearchCriteria()
        {
            var result = new List<SearchCriteriaBase>();

            _mockIndexer.Setup(v => v.Fetch(It.IsAny<WorkSearchCriteria>()))
                .Callback<WorkSearchCriteria>(s => result.Add(s))
                .Returns(Task.FromResult<IList<Parser.Model.ReleaseInfo>>(new List<Parser.Model.ReleaseInfo>()));

            return result;
        }

        [Test]
        public async Task Tags_IndexerTags_ResearcherNoTags_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 3 }
            });

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(_firstWork, false, true, false);

            var criteria = allCriteria.OfType<WorkSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task Tags_IndexerNoTags_ResearcherTags_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1
            });

            _researcher = Builder<Researcher>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3 })
                .Build();

            Mocker.GetMock<IResearcherService>()
                .Setup(v => v.GetResearcher(_researcher.Id))
                .Returns(_researcher);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(_firstWork, false, true, false);

            var criteria = allCriteria.OfType<WorkSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndResearcherTagsMatch_IndexerIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _researcher = Builder<Researcher>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 3, 4, 5 })
                .Build();

            Mocker.GetMock<IResearcherService>()
                .Setup(v => v.GetResearcher(_researcher.Id))
                .Returns(_researcher);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(_firstWork, false, true, false);

            var criteria = allCriteria.OfType<WorkSearchCriteria>().ToList();

            criteria.Count.Should().Be(1);
        }

        [Test]
        public async Task Tags_IndexerAndResearcherTagsMismatch_IndexerNotIncluded()
        {
            _mockIndexer.SetupGet(s => s.Definition).Returns(new IndexerDefinition
            {
                Id = 1,
                Tags = new HashSet<int> { 1, 2, 3 }
            });

            _researcher = Builder<Researcher>.CreateNew()
                .With(v => v.Monitored = true)
                .With(v => v.Tags = new HashSet<int> { 4, 5, 6 })
                .Build();

            Mocker.GetMock<IResearcherService>()
                .Setup(v => v.GetResearcher(_researcher.Id))
                .Returns(_researcher);

            var allCriteria = WatchForSearchCriteria();

            await Subject.WorkSearch(_firstWork, false, true, false);

            var criteria = allCriteria.OfType<WorkSearchCriteria>().ToList();

            criteria.Count.Should().Be(0);
        }

        [Test]
        public async Task researcher_search_should_search_shared_works_as_their_home_researchers()
        {
            var home = new Researcher { Id = 20, ResearcherMetadataId = 200, Tags = new HashSet<int>() };
            _researcher.ResearcherMetadataId = 100;
            _researcher.Tags = new HashSet<int>();

            Mocker.GetMock<IResearcherService>().Setup(v => v.GetResearcherByMetadataId(200)).Returns(home);
            Mocker.GetMock<IWorkService>().Setup(v => v.GetLinkedWorks(_researcher.Id)).Returns(new List<Work>
            {
                new Work { Id = 1, ResearcherMetadataId = 100, Monitored = true },
                new Work { Id = 2, ResearcherMetadataId = 200, Monitored = true },
                new Work { Id = 3, ResearcherMetadataId = 200, Monitored = false }
            });

            var searched = new List<ResearcherSearchCriteria>();
            _mockIndexer.Setup(v => v.Fetch(It.IsAny<ResearcherSearchCriteria>()))
                .Callback<ResearcherSearchCriteria>(s => searched.Add(s))
                .Returns(Task.FromResult<IList<Parser.Model.ReleaseInfo>>(new List<Parser.Model.ReleaseInfo>()));

            await Subject.ResearcherSearch(_researcher.Id, false, true, false);

            searched.Select(s => s.Researcher).Should().Equal(_researcher, home);
            searched.Select(s => s.Works.Single().Id).Should().Equal(1, 2);
        }
    }
}
