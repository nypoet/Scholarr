using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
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
    public class AddResearcherFixture : CoreTest<AddResearcherService>
    {
        private Researcher _fakeResearcher;

        [SetUp]
        public void Setup()
        {
            _fakeResearcher = Builder<Researcher>
                .CreateNew()
                .With(s => s.Path = null)
                .Build();
            _fakeResearcher.Works = new List<Work>();

            Mocker.GetMock<IResearcherService>()
                .Setup(s => s.AddResearcher(It.IsAny<Researcher>(), It.IsAny<bool>()))
                .Returns<Researcher, bool>((researcher, _) => researcher);
        }

        private void GivenValidResearcher(string scholarrId)
        {
            Mocker.GetMock<IProvideResearcherInfo>()
                .Setup(s => s.GetResearcherInfo(scholarrId, false))
                .Returns(_fakeResearcher);
        }

        private void GivenValidPath()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetResearcherFolder(It.IsAny<Researcher>(), null))
                  .Returns<Researcher, NamingConfig>((c, n) => c.Name);

            Mocker.GetMock<IAddResearcherValidator>()
                  .Setup(s => s.Validate(It.IsAny<Researcher>()))
                  .Returns(new ValidationResult());
        }

        [Test]
        public void should_be_able_to_add_a_researcher_without_passing_in_name()
        {
            var newResearcher = new Researcher
            {
                ForeignResearcherId = "ce09ea31-3d4a-4487-a797-e315175457a0",
                RootFolderPath = @"C:\Test\Music"
            };

            GivenValidResearcher(newResearcher.ForeignResearcherId);
            GivenValidPath();

            var researcher = Subject.AddResearcher(newResearcher);

            researcher.Name.Should().Be(_fakeResearcher.Name);
        }

        private static Researcher NamedResearcher() => new Researcher
        {
            Metadata = new ResearcherMetadata { ForeignResearcherId = "A5059809226", Name = "Thaier S. Hayajneh" },
            RootFolderPath = @"C:\Test\Papers"
        };

        [Test]
        public void should_add_a_named_researcher_at_once_without_asking_the_provider()
        {
            GivenValidPath();

            var researcher = Subject.AddResearcher(NamedResearcher());

            researcher.Path.Should().Be(Path.Combine(@"C:\Test\Papers", "Thaier S. Hayajneh"));
            researcher.Metadata.Value.TitleSlug.Should().Be("A5059809226");
            researcher.Metadata.Value.SortName.Should().Be("thaier s. hayajneh");
            researcher.Metadata.Value.NameLastFirst.Should().Be("Hayajneh, Thaier S.");
            researcher.CleanName.Should().NotBeNullOrWhiteSpace();

            Mocker.GetMock<IProvideResearcherInfo>().Verify(s => s.GetResearcherInfo(It.IsAny<string>(), It.IsAny<bool>()), Times.Never());

            // The background refresh is what fills in the details and works
            Mocker.GetMock<IResearcherService>().Verify(s => s.AddResearcher(It.IsAny<Researcher>(), true), Times.Once());
        }

        [Test]
        public void should_add_a_named_researcher_when_the_provider_is_unavailable()
        {
            GivenValidPath();
            Mocker.GetMock<IProvideResearcherInfo>()
                  .Setup(s => s.GetResearcherInfo(It.IsAny<string>(), It.IsAny<bool>()))
                  .Throws(new MetadataProviderException("unreachable"));

            Subject.AddResearcher(NamedResearcher()).Name.Should().Be("Thaier S. Hayajneh");
        }

        [Test]
        public void should_have_proper_path()
        {
            var newResearcher = new Researcher
            {
                ForeignResearcherId = "ce09ea31-3d4a-4487-a797-e315175457a0",
                RootFolderPath = @"C:\Test\Music"
            };

            GivenValidResearcher(newResearcher.ForeignResearcherId);
            GivenValidPath();

            var researcher = Subject.AddResearcher(newResearcher);

            researcher.Path.Should().Be(Path.Combine(newResearcher.RootFolderPath, _fakeResearcher.Name));
        }

        [Test]
        public void should_throw_if_researcher_validation_fails()
        {
            var newResearcher = new Researcher
            {
                ForeignResearcherId = "ce09ea31-3d4a-4487-a797-e315175457a0",
                Path = @"C:\Test\Music\Name1"
            };

            GivenValidResearcher(newResearcher.ForeignResearcherId);

            Mocker.GetMock<IAddResearcherValidator>()
                  .Setup(s => s.Validate(It.IsAny<Researcher>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddResearcher(newResearcher));
        }

        [Test]
        public void should_throw_if_researcher_cannot_be_found()
        {
            var newResearcher = new Researcher
            {
                ForeignResearcherId = "ce09ea31-3d4a-4487-a797-e315175457a0",
                Path = @"C:\Test\Music\Name1"
            };

            Mocker.GetMock<IProvideResearcherInfo>()
                  .Setup(s => s.GetResearcherInfo(newResearcher.ForeignResearcherId, false))
                  .Throws(new ResearcherNotFoundException(newResearcher.ForeignResearcherId));

            Mocker.GetMock<IAddResearcherValidator>()
                  .Setup(s => s.Validate(It.IsAny<Researcher>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddResearcher(newResearcher));

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_disambiguate_if_researcher_folder_exists()
        {
            var newResearcher = new Researcher
            {
                ForeignResearcherId = "ce09ea31-3d4a-4487-a797-e315175457a0",
                Path = @"C:\Test\Music\Name1",
            };

            _fakeResearcher.Metadata = Builder<ResearcherMetadata>.CreateNew().With(x => x.Disambiguation = "Disambiguation").Build();

            GivenValidResearcher(newResearcher.ForeignResearcherId);
            GivenValidPath();

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path))
                .Returns(true);

            var researcher = Subject.AddResearcher(newResearcher);
            researcher.Path.Should().Be(newResearcher.Path + " (Disambiguation)");
        }

        [Test]
        public void should_disambiguate_with_numbers_if_researcher_folder_still_exists()
        {
            var newResearcher = new Researcher
            {
                ForeignResearcherId = "ce09ea31-3d4a-4487-a797-e315175457a0",
                Path = @"C:\Test\Music\Name1",
            };

            _fakeResearcher.Metadata = Builder<ResearcherMetadata>.CreateNew().With(x => x.Disambiguation = "Disambiguation").Build();

            GivenValidResearcher(newResearcher.ForeignResearcherId);
            GivenValidPath();

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path))
                .Returns(true);

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path + " (Disambiguation)"))
                .Returns(true);

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path + " (Disambiguation) (1)"))
                .Returns(true);

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path + " (Disambiguation) (2)"))
                .Returns(true);

            var researcher = Subject.AddResearcher(newResearcher);
            researcher.Path.Should().Be(newResearcher.Path + " (Disambiguation) (3)");
        }

        [Test]
        public void should_disambiguate_with_numbers_if_researcher_folder_exists_and_no_disambiguation()
        {
            var newResearcher = new Researcher
            {
                ForeignResearcherId = "ce09ea31-3d4a-4487-a797-e315175457a0",
                Path = @"C:\Test\Music\Name1",
            };

            _fakeResearcher.Metadata = Builder<ResearcherMetadata>.CreateNew().With(x => x.Disambiguation = string.Empty).Build();

            GivenValidResearcher(newResearcher.ForeignResearcherId);
            GivenValidPath();

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path))
                .Returns(true);

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path + " (1)"))
                .Returns(true);

            Mocker.GetMock<IResearcherService>()
                .Setup(x => x.ResearcherPathExists(newResearcher.Path + " (2)"))
                .Returns(true);

            var researcher = Subject.AddResearcher(newResearcher);
            researcher.Path.Should().Be(newResearcher.Path + " (3)");
        }
    }
}
