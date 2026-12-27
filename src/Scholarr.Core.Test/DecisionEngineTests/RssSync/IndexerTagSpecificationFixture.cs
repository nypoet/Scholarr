using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.DecisionEngine.Specifications.RssSync;
using Scholarr.Core.Indexers;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class IndexerTagSpecificationFixture : CoreTest<IndexerTagSpecification>
    {
        private IndexerTagSpecification _specification;

        private RemoteWork _parseResultMulti;
        private IndexerDefinition _fakeIndexerDefinition;
        private Author _fakeAuthor;
        private Work _firstWork;
        private Work _secondWork;
        private ReleaseInfo _fakeRelease;

        [SetUp]
        public void Setup()
        {
            _fakeIndexerDefinition = new IndexerDefinition
            {
                Tags = new HashSet<int>()
            };

            Mocker
                .GetMock<IIndexerFactory>()
                .Setup(m => m.Get(It.IsAny<int>()))
                .Throws(new ModelNotFoundException(typeof(IndexerDefinition), -1));

            Mocker
                .GetMock<IIndexerFactory>()
                .Setup(m => m.Get(1))
                .Returns(_fakeIndexerDefinition);

            _specification = Mocker.Resolve<IndexerTagSpecification>();

            _fakeAuthor = Builder<Author>.CreateNew()
                .With(c => c.Monitored = true)
                .With(c => c.Tags = new HashSet<int>())
                .Build();

            _fakeRelease = new ReleaseInfo
            {
                IndexerId = 1
            };

            _firstWork = new Work { Monitored = true };
            _secondWork = new Work { Monitored = true };

            var doubleWorkList = new List<Work> { _firstWork, _secondWork };

            _parseResultMulti = new RemoteWork
            {
                Author = _fakeAuthor,
                Books = doubleWorkList,
                Release = _fakeRelease
            };
        }

        [Test]
        public void indexer_and_author_without_tags_should_return_true()
        {
            _fakeIndexerDefinition.Tags = new HashSet<int>();
            _fakeAuthor.Tags = new HashSet<int>();

            _specification.IsSatisfiedBy(_parseResultMulti, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeTrue();
        }

        [Test]
        public void indexer_with_tags_author_without_tags_should_return_false()
        {
            _fakeIndexerDefinition.Tags = new HashSet<int> { 123 };
            _fakeAuthor.Tags = new HashSet<int>();

            _specification.IsSatisfiedBy(_parseResultMulti, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeFalse();
        }

        [Test]
        public void indexer_without_tags_author_with_tags_should_return_true()
        {
            _fakeIndexerDefinition.Tags = new HashSet<int>();
            _fakeAuthor.Tags = new HashSet<int> { 123 };

            _specification.IsSatisfiedBy(_parseResultMulti, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeTrue();
        }

        [Test]
        public void indexer_with_tags_author_with_matching_tags_should_return_true()
        {
            _fakeIndexerDefinition.Tags = new HashSet<int> { 123, 456 };
            _fakeAuthor.Tags = new HashSet<int> { 123, 789 };

            _specification.IsSatisfiedBy(_parseResultMulti, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeTrue();
        }

        [Test]
        public void indexer_with_tags_author_with_different_tags_should_return_false()
        {
            _fakeIndexerDefinition.Tags = new HashSet<int> { 456 };
            _fakeAuthor.Tags = new HashSet<int> { 123, 789 };

            _specification.IsSatisfiedBy(_parseResultMulti, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeFalse();
        }

        [Test]
        public void release_without_indexerid_should_return_true()
        {
            _fakeIndexerDefinition.Tags = new HashSet<int> { 456 };
            _fakeAuthor.Tags = new HashSet<int> { 123, 789 };
            _fakeRelease.IndexerId = 0;

            _specification.IsSatisfiedBy(_parseResultMulti, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeTrue();
        }

        [Test]
        public void release_with_invalid_indexerid_should_return_true()
        {
            _fakeIndexerDefinition.Tags = new HashSet<int> { 456 };
            _fakeAuthor.Tags = new HashSet<int> { 123, 789 };
            _fakeRelease.IndexerId = 2;

            _specification.IsSatisfiedBy(_parseResultMulti, new WorkSearchCriteria { MonitoredWorksOnly = true }).Accepted.Should().BeTrue();
        }
    }
}
