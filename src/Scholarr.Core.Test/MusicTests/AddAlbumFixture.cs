using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Organizer;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class AddWorkFixture : CoreTest<AddWorkService>
    {
        private Researcher _fakeResearcher;
        private Work _fakeWork;

        [SetUp]
        public void Setup()
        {
            _fakeResearcher = Builder<Researcher>
                .CreateNew()
                .With(s => s.Path = null)
                .With(s => s.Metadata = Builder<ResearcherMetadata>.CreateNew().Build())
                .Build();
        }

        private void GivenValidWork(string workId, string workVersionId)
        {
            _fakeWork = Builder<Work>
                .CreateNew()
                .With(x => x.Editions = Builder<WorkVersion>
                      .CreateListOfSize(1)
                      .TheFirst(1)
                      .With(e => e.ForeignEditionId = workVersionId)
                      .With(e => e.Monitored = true)
                      .BuildList())
                .Build();

            Mocker.GetMock<IProvideWorkInfo>()
                .Setup(s => s.GetWorkInfo(workId))
                .Returns(Tuple.Create(_fakeResearcher.Metadata.Value.ForeignAuthorId,
                                      _fakeWork,
                                      new List<ResearcherMetadata> { _fakeResearcher.Metadata.Value }));

            Mocker.GetMock<IAddResearcherService>()
                .Setup(s => s.AddResearcher(It.IsAny<Researcher>(), It.IsAny<bool>()))
                .Returns(_fakeResearcher);
        }

        private void GivenValidPath()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetResearcherFolder(It.IsAny<Researcher>(), null))
                  .Returns<Researcher, NamingConfig>((c, n) => c.Name);
        }

        private Work WorkToAdd(string workVersionId, string workId, string researcherId)
        {
            return new Work
            {
                ForeignBookId = workId,
                Editions = new List<WorkVersion>
                {
                    new WorkVersion
                    {
                        ForeignEditionId = workVersionId,
                        Monitored = true
                    }
                },
                AuthorMetadata = new ResearcherMetadata
                {
                    ForeignAuthorId = researcherId
                }
            };
        }

        [Test]
        public void should_be_able_to_add_a_work_without_passing_in_name()
        {
            var newWork = WorkToAdd("edition", "book", "author");

            GivenValidWork("book", "edition");
            GivenValidPath();

            var work = Subject.AddWork(newWork);

            work.Title.Should().Be(_fakeWork.Title);
        }

        // An import list may name only the work (#102)
        [Test]
        public void should_keep_the_default_version_when_none_is_given()
        {
            var newWork = WorkToAdd("edition", "book", "author");
            newWork.Editions = new List<WorkVersion>();

            GivenValidWork("book", "edition");
            GivenValidPath();

            Subject.AddWork(newWork).Editions.Value.Should().ContainSingle(e => e.Monitored && e.ForeignEditionId == "edition");
        }

        private Work NamedWork()
        {
            var work = WorkToAdd("W2", "W1", "A5059809226");
            work.Title = "A survey of wireless sensor network security";
            work.AuthorMetadata.Value.Name = "Thaier S. Hayajneh";
            work.Researcher = new Researcher { Metadata = work.AuthorMetadata.Value };

            Mocker.GetMock<IAddResearcherService>()
                .Setup(s => s.AddResearcher(It.IsAny<Researcher>(), It.IsAny<bool>()))
                .Returns(_fakeResearcher);

            return work;
        }

        [Test]
        public void should_add_a_named_work_at_once_without_asking_the_provider()
        {
            var work = Subject.AddWork(NamedWork());

            work.Title.Should().Be("A survey of wireless sensor network security");
            work.CleanTitle.Should().NotBeNullOrWhiteSpace();
            work.TitleSlug.Should().Be("W1");
            work.Editions.Value.Should().ContainSingle(e => e.Monitored && e.ManualAdd);
            work.AuthorMetadataId.Should().Be(_fakeResearcher.AuthorMetadataId);

            Mocker.GetMock<IProvideWorkInfo>().Verify(s => s.GetWorkInfo(It.IsAny<string>()), Times.Never());
            Mocker.GetMock<IAddResearcherService>().Verify(s => s.AddResearcher(It.Is<Researcher>(a => a.Metadata.Value.ForeignAuthorId == "A5059809226"), false), Times.Once());
            Mocker.GetMock<IWorkService>().Verify(s => s.AddWork(work, true), Times.Once());
        }

        [Test]
        public void should_add_a_named_work_when_the_provider_is_unavailable()
        {
            Mocker.GetMock<IProvideWorkInfo>()
                .Setup(s => s.GetWorkInfo(It.IsAny<string>()))
                .Throws(new MetadataProviderException("OpenAlex is unavailable"));

            Subject.AddWork(NamedWork()).ForeignBookId.Should().Be("W1");
        }

        [Test]
        public void should_throw_if_work_cannot_be_found()
        {
            var newWork = WorkToAdd("edition", "book", "author");

            Mocker.GetMock<IProvideWorkInfo>()
                  .Setup(s => s.GetWorkInfo("book"))
                  .Throws(new WorkNotFoundException("edition"));

            Assert.Throws<ValidationException>(() => Subject.AddWork(newWork));

            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
