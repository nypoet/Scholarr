using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.Organizer;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.OrganizerTests
{
    // The naming examples in Settings use Thaier S. Hayajneh's most-cited work (#44)
    [TestFixture]
    public class FileNameSampleServiceFixture : CoreTest<FileNameSampleService>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IBuildFileNames>(Mocker.Resolve<FileNameBuilder>());
            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));
            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());

            _namingConfig = NamingConfig.Default;
        }

        [Test]
        public void default_formats_should_show_the_sample_paper()
        {
            Subject.GetStandardTrackSample(_namingConfig).FileName
                .Should().Be("Healthcare Blockchain System Using Smart Contracts (2018)");
            Subject.GetMultiDiscTrackSample(_namingConfig).FileName
                .Should().Be("Healthcare Blockchain System Using Smart Contracts (2018) (1)");
            Subject.GetResearcherFolderSample(_namingConfig).Should().Be("Thaier S. Hayajneh");
        }

        [Test]
        public void paper_tokens_should_show_the_sample_values()
        {
            _namingConfig.StandardBookFormat = "{Researcher LastName} {Work Year} - {Venue} - {Work Doi} - {Work Type} - {Work OpenAlexId}";

            Subject.GetStandardTrackSample(_namingConfig).FileName
                .Should().Be("Hayajneh 2018 - Journal of Medical Systems - 10.1007_s10916-018-0982-x - Article - W2805383889");
        }

        [Test]
        public void original_name_should_be_the_downloaded_file_name()
        {
            _namingConfig.RenameBooks = false;

            Subject.GetStandardTrackSample(_namingConfig).FileName.Should().Be("s10916-018-0982-x");
        }
    }
}
