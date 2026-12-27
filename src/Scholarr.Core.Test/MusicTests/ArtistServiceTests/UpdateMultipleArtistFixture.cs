using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Organizer;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests.AuthorServiceTests
{
    [TestFixture]
    public class UpdateMultipleResearcherFixture : CoreTest<ResearcherService>
    {
        private List<Researcher> _researchers;

        [SetUp]
        public void Setup()
        {
            _researchers = Builder<Researcher>.CreateListOfSize(5)
                .All()
                .With(s => s.QualityProfileId = 1)
                .With(s => s.Monitored)
                .With(s => s.Path = @"C:\Test\name".AsOsAgnostic())
                .With(s => s.RootFolderPath = "")
                .Build().ToList();
        }

        [Test]
        public void should_call_repo_updateMany()
        {
            Subject.UpdateResearchers(_researchers, false);

            Mocker.GetMock<IResearcherRepository>().Verify(v => v.UpdateMany(_researchers), Times.Once());
        }

        [Test]
        public void should_update_path_when_rootFolderPath_is_supplied()
        {
            Mocker.GetMock<IBuildFileNames>()
                .Setup(s => s.GetResearcherFolder(It.IsAny<Researcher>(), null))
                .Returns<Researcher, NamingConfig>((c, n) => c.Name);

            var newRoot = @"C:\Test\Music2".AsOsAgnostic();
            _researchers.ForEach(s => s.RootFolderPath = newRoot);

            Mocker.GetMock<IBuildResearcherPaths>()
                .Setup(s => s.BuildPath(It.IsAny<Researcher>(), false))
                .Returns<Researcher, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Name));

            Subject.UpdateResearchers(_researchers, false).ForEach(s => s.Path.Should().StartWith(newRoot));
        }

        [Test]
        public void should_not_update_path_when_rootFolderPath_is_empty()
        {
            Subject.UpdateResearchers(_researchers, false).ForEach(s =>
            {
                var expectedPath = _researchers.Single(ser => ser.Id == s.Id).Path;
                s.Path.Should().Be(expectedPath);
            });
        }

        [Test]
        public void should_be_able_to_update_many_researcher()
        {
            var researcher = Builder<Researcher>.CreateListOfSize(50)
                                        .All()
                                        .With(s => s.Path = (@"C:\Test\Music\" + s.Path).AsOsAgnostic())
                                        .Build()
                                        .ToList();

            Mocker.GetMock<IBuildFileNames>()
                .Setup(s => s.GetResearcherFolder(It.IsAny<Researcher>(), null))
                .Returns<Researcher, NamingConfig>((c, n) => c.Name);

            var newRoot = @"C:\Test\Music2".AsOsAgnostic();
            researcher.ForEach(s => s.RootFolderPath = newRoot);

            Subject.UpdateResearchers(researcher, false);
        }
    }
}
