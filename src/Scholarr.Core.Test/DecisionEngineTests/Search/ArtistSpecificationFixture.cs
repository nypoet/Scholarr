using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine.Specifications.Search;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.DecisionEngineTests.Search
{
    [TestFixture]
    public class ResearcherSpecificationFixture : TestBase<ResearcherSpecification>
    {
        private Researcher _researcher1;
        private Researcher _researcher2;
        private RemoteWork _remoteWork = new RemoteWork();
        private SearchCriteriaBase _searchCriteria = new WorkSearchCriteria();

        [SetUp]
        public void Setup()
        {
            _researcher1 = Builder<Researcher>.CreateNew().With(s => s.Id = 1).Build();
            _researcher2 = Builder<Researcher>.CreateNew().With(s => s.Id = 2).Build();

            _remoteWork.Researcher = _researcher1;
        }

        [Test]
        public void should_return_false_if_researcher_doesnt_match()
        {
            _searchCriteria.Researcher = _researcher2;

            Subject.IsSatisfiedBy(_remoteWork, _searchCriteria).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_researcher_ids_match()
        {
            _searchCriteria.Researcher = _researcher1;

            Subject.IsSatisfiedBy(_remoteWork, _searchCriteria).Accepted.Should().BeTrue();
        }
    }
}
