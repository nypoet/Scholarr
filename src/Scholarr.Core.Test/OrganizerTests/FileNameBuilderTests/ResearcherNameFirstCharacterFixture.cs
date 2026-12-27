using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Organizer;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class ResearcherNameFirstCharacterFixture : CoreTest<FileNameBuilder>
    {
        private Researcher _researcher;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>
                    .CreateNew()
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameWorks = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));
        }

        [TestCase("The Mist", "M", "The Mist")]
        [TestCase("A", "A", "A")]
        [TestCase("30 Rock", "3", "30 Rock")]
        public void should_get_expected_folder_name_back(string title, string parent, string child)
        {
            _researcher.Name = title;
            _namingConfig.ResearcherFolderFormat = "{Author NameFirstCharacter}\\{Author Name}";

            Subject.GetResearcherFolder(_researcher).Should().Be(Path.Combine(parent, child));
        }

        [Test]
        public void should_be_able_to_use_lower_case_first_character()
        {
            _researcher.Name = "Westworld";
            _namingConfig.ResearcherFolderFormat = "{author namefirstcharacter}\\{author name}";

            Subject.GetResearcherFolder(_researcher).Should().Be(Path.Combine("w", "westworld"));
        }
    }
}
