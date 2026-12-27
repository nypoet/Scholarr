using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Indexers;
using Scholarr.Core.Indexers.TorrentRss;
using Scholarr.Core.Parser.Model;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class EarlyReleaseSpecificationFixture : TestBase<EarlyReleaseSpecification>
    {
        private Researcher _researcher;
        private Work _work1;
        private Work _work2;
        private RemoteWork _remoteWork;
        private IndexerDefinition _indexerDefinition;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>.CreateNew().With(s => s.Id = 1).Build();
            _work1 = Builder<Work>.CreateNew().With(s => s.ReleaseDate = DateTime.Today).Build();
            _work2 = Builder<Work>.CreateNew().With(s => s.ReleaseDate = DateTime.Today).Build();

            _remoteWork = new RemoteWork
            {
                Researcher = _researcher,
                Books = new List<Work> { _work1 },
                Release = new TorrentInfo
                {
                    IndexerId = 1,
                    Title = "Author - Book [FLAC-RlsGrp]",
                    PublishDate = DateTime.Today
                }
            };

            _indexerDefinition = new IndexerDefinition
            {
                Settings = new TorrentRssIndexerSettings { EarlyReleaseLimit = 5 }
            };

            Mocker.GetMock<IIndexerFactory>()
                  .Setup(v => v.Get(1))
                  .Returns(_indexerDefinition);
        }

        private void GivenPublishDateFromToday(int days)
        {
            _remoteWork.Release.PublishDate = DateTime.Today.AddDays(days);
        }

        [Test]
        public void should_return_true_if_indexer_not_specified()
        {
            _remoteWork.Release.IndexerId = 0;

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_release_contains_multiple_works()
        {
            _remoteWork.Books.Add(_work2);

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_indexer_no_longer_exists()
        {
            Mocker.GetMock<IIndexerFactory>()
                  .Setup(v => v.Get(It.IsAny<int>()))
                  .Callback<int>(i => { throw new ModelNotFoundException(typeof(IndexerDefinition), i); });

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(-2)]
        [TestCase(-5)]
        public void should_return_true_if_publish_date_above_or_equal_to_limit(int days)
        {
            GivenPublishDateFromToday(days);

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(-10)]
        [TestCase(-20)]
        public void should_return_false_if_publish_date_belove_limit(int days)
        {
            GivenPublishDateFromToday(days);

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [TestCase(-10)]
        [TestCase(-100)]
        public void should_return_true_if_limit_null(int days)
        {
            GivenPublishDateFromToday(days);

            _indexerDefinition.Settings = new TorrentRssIndexerSettings { EarlyReleaseLimit = null };

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }
    }
}
