using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Qualities;
using Scholarr.Core.ResearcherStats;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.AuthorStatsTests
{
    [TestFixture]
    public class ResearcherStatisticsFixture : DbTest<ResearcherStatisticsRepository, Researcher>
    {
        private Researcher _researcher;
        private Work _work;
        private WorkVersion _workVersion;
        private List<WorkFile> _workFiles;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>.CreateNew()
                .With(a => a.ResearcherMetadataId = 10)
                .BuildNew();
            Db.Insert(_researcher);

            _work = Builder<Work>.CreateNew()
                .With(e => e.ReleaseDate = DateTime.Today.AddDays(-5))
                .With(e => e.ResearcherMetadataId = 10)
                .BuildNew();
            Db.Insert(_work);

            _workVersion = Builder<WorkVersion>.CreateNew()
                .With(e => e.WorkId = _work.Id)
                .With(e => e.Monitored = true)
                .BuildNew();
            Db.Insert(_workVersion);

            _workFiles = Builder<WorkFile>.CreateListOfSize(2)
                .All()
                .With(x => x.Id = 0)
                .With(e => e.Researcher = _researcher)
                .With(e => e.WorkVersion = _workVersion)
                .With(e => e.VersionId = _workVersion.Id)
                .With(e => e.Quality = new QualityModel(Quality.MP3))
                .BuildList();
        }

        private void GivenWorkFile()
        {
            Db.Insert(_workFiles[0]);
        }

        private void GivenTwoWorkFiles()
        {
            Db.InsertMany(_workFiles);
        }

        [Test]
        public void should_get_stats_for_researcher()
        {
            var stats = Subject.ResearcherStatistics();

            stats.Should().HaveCount(1);
        }

        [Test]
        public void should_not_include_unmonitored_work_in_work_count()
        {
            var stats = Subject.ResearcherStatistics();

            stats.Should().HaveCount(1);
            stats.First().WorkCount.Should().Be(0);
        }

        [Test]
        public void should_include_unmonitored_work_with_file_in_work_count()
        {
            GivenWorkFile();

            var stats = Subject.ResearcherStatistics();

            stats.Should().HaveCount(1);
            stats.First().WorkCount.Should().Be(1);
        }

        [Test]
        public void should_have_size_on_disk_of_zero_when_no_work_file()
        {
            var stats = Subject.ResearcherStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(0);
        }

        [Test]
        public void should_have_size_on_disk_when_work_file_exists()
        {
            GivenWorkFile();

            var stats = Subject.ResearcherStatistics();

            stats.Should().HaveCount(1);
            stats.First().SizeOnDisk.Should().Be(_workFiles[0].Size);
        }

        [Test]
        public void should_count_work_with_two_files_as_one_work()
        {
            GivenTwoWorkFiles();

            var stats = Subject.ResearcherStatistics();

            Db.All<WorkFile>().Should().HaveCount(2);
            stats.Should().HaveCount(1);

            var workStats = stats.First();

            workStats.TotalWorkCount.Should().Be(1);
            workStats.WorkCount.Should().Be(1);
            workStats.AvailableWorkCount.Should().Be(1);
            workStats.SizeOnDisk.Should().Be(_workFiles.Sum(x => x.Size));
            workStats.WorkFileCount.Should().Be(2);
        }
    }
}
