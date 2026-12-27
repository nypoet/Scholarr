using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Organizer;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.OrganizerTests
{
    [TestFixture]

    public class GetResearcherFolderFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [TestCase("Avenged Sevenfold", "{Author Name}", "Avenged Sevenfold")]
        [TestCase("Avenged Sevenfold", "{Author.Name}", "Avenged.Sevenfold")]
        [TestCase("AC/DC", "{Author Name}", "AC+DC")]
        [TestCase("In the Woods...", "{Author.Name}", "In.the.Woods")]
        [TestCase("3OH!3", "{Author.Name}", "3OH!3")]
        [TestCase("Avenged Sevenfold", ".{Author.Name}.", "Avenged.Sevenfold")]
        public void should_use_researcherFolderFormat_to_build_folder_name(string researcherName, string format, string expected)
        {
            _namingConfig.ResearcherFolderFormat = format;

            var researcher = new Researcher { Name = researcherName };

            Subject.GetResearcherFolder(researcher).Should().Be(expected);
        }
    }
}
