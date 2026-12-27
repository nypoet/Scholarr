using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Api.V1.RootFolders;
using Scholarr.Core.Books;
using Scholarr.Core.Qualities;

namespace Scholarr.Integration.Test.ApiTests.WantedTests
{
    [TestFixture]
    [Ignore("Waiting for metadata to be back again", Until = "2026-01-15 00:00:00Z")]
    public class CutoffUnmetFixture : IntegrationTest
    {
        [SetUp]
        public void Setup()
        {
            // Add a root folder
            RootFolders.Post(new RootFolderResource
            {
                Name = "TestLibrary",
                Path = ResearcherRootFolder,
                DefaultMetadataProfileId = 1,
                DefaultQualityProfileId = 1,
                DefaultMonitorOption = MonitorTypes.All
            });
        }

        [Test]
        [Order(2)]
        public void cutoff_should_have_monitored_items()
        {
            EnsureProfileCutoff(1, Quality.AZW3, true);
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray", true);
            EnsureWorkFile(researcher, 1, "43765115", Quality.MOBI);

            var result = WantedCutoffUnmet.GetPaged(0, 15, "releaseDate", "desc");

            result.Records.Should().NotBeEmpty();
        }

        [Test]
        [Order(2)]
        public void cutoff_should_not_have_unmonitored_items()
        {
            EnsureProfileCutoff(1, Quality.AZW3, true);
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray", false);
            EnsureWorkFile(researcher, 1, "43765115", Quality.MOBI);

            var result = WantedCutoffUnmet.GetPaged(0, 15, "releaseDate", "desc");

            result.Records.Should().BeEmpty();
        }

        [Test]
        [Order(2)]
        public void cutoff_should_have_researcher()
        {
            EnsureProfileCutoff(1, Quality.AZW3, true);
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray", true);
            EnsureWorkFile(researcher, 1, "43765115", Quality.MOBI);

            var result = WantedCutoffUnmet.GetPagedIncludeResearcher(0, 15, "releaseDate", "desc", includeResearcher: true);

            result.Records.First().Author.Should().NotBeNull();
            result.Records.First().Author.AuthorName.Should().Be("Andrew Hunter Murray");
        }

        [Test]
        [Order(2)]
        public void cutoff_should_not_have_researcher()
        {
            EnsureProfileCutoff(1, Quality.AZW3, true);
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray", true);
            EnsureWorkFile(researcher, 1, "43765115", Quality.MOBI);

            var result = WantedCutoffUnmet.GetPagedIncludeResearcher(0, 15, "releaseDate", "desc", includeResearcher: false);

            result.Records.First().Author.Should().BeNull();
        }

        [Test]
        [Order(2)]
        public void cutoff_should_have_unmonitored_items()
        {
            EnsureProfileCutoff(1, Quality.AZW3, true);
            var researcher = EnsureResearcher("14586394", "43765115", "Andrew Hunter Murray", false);
            EnsureWorkFile(researcher, 1, "43765115", Quality.MOBI);

            var result = WantedCutoffUnmet.GetPaged(0, 15, "releaseDate", "desc", "monitored", false);

            result.Records.Should().NotBeEmpty();
        }
    }
}
