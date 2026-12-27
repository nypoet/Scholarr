using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Organizer;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.OrganizerTests
{
    [TestFixture]
    [Ignore("Don't use book folder in scholarr")]
    public class BuildFilePathFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [Test]
        public void should_clean_work_folder_when_it_contains_illegal_characters_in_work_or_researcher_title()
        {
            var filename = @"bookfile";
            var expectedPath = @"C:\Test\Fake- The Author\Fake- The Book\bookfile.mobi";

            var fakeResearcher = Builder<Researcher>.CreateNew()
                .With(s => s.Name = "Fake: The Author")
                .With(s => s.Path = @"C:\Test\Fake- The Author".AsOsAgnostic())
                .Build();

            var fakeWork = Builder<Work>.CreateNew()
                .With(s => s.Title = "Fake: Book")
                .Build();

            var fakeWorkVersion = Builder<WorkVersion>
                .CreateNew()
                .With(s => s.Title = fakeWork.Title)
                .With(s => s.Work = fakeWork)
                .Build();

            Subject.BuildWorkFilePath(fakeResearcher, fakeWorkVersion, filename, ".mobi").Should().Be(expectedPath.AsOsAgnostic());
        }
    }
}
