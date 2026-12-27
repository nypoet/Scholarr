using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine.Specifications.RssSync;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class MonitoredWorkSpecificationFixture : CoreTest<MonitoredWorkSpecification>
    {
        private MonitoredWorkSpecification _monitoredWorkSpecification;

        private RemoteWork _parseResultMulti;
        private RemoteWork _parseResultSingle;
        private Researcher _fakeResearcher;
        private Work _firstWork;
        private Work _secondWork;

        [SetUp]
        public void Setup()
        {
            _monitoredWorkSpecification = Mocker.Resolve<MonitoredWorkSpecification>();
            Mocker.GetMock<IWorkService>().Setup(s => s.WithMonitoredResearcher(It.IsAny<IEnumerable<int>>())).Returns(new List<int>());

            _fakeResearcher = Builder<Researcher>.CreateNew()
                .With(c => c.Monitored = true)
                .Build();

            _firstWork = new Work { Monitored = true };
            _secondWork = new Work { Monitored = true };

            var singleWorkList = new List<Work> { _firstWork };
            var doubleWorkList = new List<Work> { _firstWork, _secondWork };

            _parseResultMulti = new RemoteWork
            {
                Researcher = _fakeResearcher,
                Books = doubleWorkList
            };

            _parseResultSingle = new RemoteWork
            {
                Researcher = _fakeResearcher,
                Books = singleWorkList
            };
        }

        private void WithFirstWorkUnmonitored()
        {
            _firstWork.Monitored = false;
        }

        private void WithSecondWorkUnmonitored()
        {
            _secondWork.Monitored = false;
        }

        [Test]
        public void setup_should_return_monitored_work_should_return_true()
        {
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void not_monitored_researcher_should_be_skipped()
        {
            _fakeResearcher.Monitored = false;
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_work_not_monitored_should_return_false()
        {
            WithFirstWorkUnmonitored();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void both_works_not_monitored_should_return_false()
        {
            WithFirstWorkUnmonitored();
            WithSecondWorkUnmonitored();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_first_work_not_monitored_should_return_false()
        {
            WithFirstWorkUnmonitored();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void only_second_work_not_monitored_should_return_false()
        {
            WithSecondWorkUnmonitored();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_for_single_work_search()
        {
            _fakeResearcher.Monitored = false;
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultSingle, new WorkSearchCriteria()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_work_is_not_monitored_and_monitoredEpisodesOnly_flag_is_false()
        {
            WithFirstWorkUnmonitored();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultSingle, new WorkSearchCriteria { MonitoredWorksOnly = false }).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_work_is_not_monitored_and_monitoredEpisodesOnly_flag_is_true()
        {
            WithFirstWorkUnmonitored();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultSingle, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_all_works_are_not_monitored_for_discography_pack_release()
        {
            WithSecondWorkUnmonitored();
            _parseResultMulti.ParsedBookInfo = new ParsedWorkInfo()
            {
                Discography = true
            };

            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_every_work_has_a_monitored_co_author()
        {
            _fakeResearcher.Monitored = false;
            _firstWork.Id = 1;
            _secondWork.Id = 2;
            Mocker.GetMock<IWorkService>().Setup(s => s.WithMonitoredResearcher(It.IsAny<IEnumerable<int>>())).Returns(new List<int> { 1 });

            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeFalse();

            WithFirstWorkUnmonitored();
            _monitoredWorkSpecification.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
        }
    }
}
