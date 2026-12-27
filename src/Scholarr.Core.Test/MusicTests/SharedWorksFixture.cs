using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Qualities;
using Scholarr.Core.ResearcherStats;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    // #90: a work shows and counts under every library researcher who wrote it, but its file stays
    // with its home researcher
    [TestFixture]
    public class SharedWorksFixture : DbTest<WorkRepository, Work>
    {
        private Researcher _hayajneh;
        private Researcher _mohd;
        private Work _shared;

        [SetUp]
        public void Setup()
        {
            _hayajneh = GivenResearcher("A5059809226", "Thaier S. Hayajneh");
            _mohd = GivenResearcher("A5009006174", "Bassam Jamil Mohd");

            GivenWork("W1", _hayajneh, -30, _hayajneh);
            _shared = GivenWork("W2", _hayajneh, -20, _mohd, _hayajneh, _mohd);
            GivenWork("W3", _mohd, -40, _mohd);
            GivenWork("W4", _mohd, 10);
        }

        private Researcher GivenResearcher(string id, string name)
        {
            var metadata = new ResearcherMetadata { ForeignResearcherId = id, TitleSlug = id, Name = name, SortName = name, NameLastFirst = name, SortNameLastFirst = name };
            Db.Insert(metadata);

            var researcher = new Researcher { ResearcherMetadataId = metadata.Id, CleanName = id, Path = "/papers/" + id };
            Db.Insert(researcher);
            researcher.Metadata = metadata;

            return researcher;
        }

        private Work GivenWork(string id, Researcher home, int days, params Researcher[] researchers)
        {
            var work = new Work { ResearcherMetadataId = home.ResearcherMetadataId, ForeignWorkId = id, TitleSlug = id, Title = id, CleanTitle = id, Monitored = true, ReleaseDate = DateTime.UtcNow.AddDays(days) };
            Db.Insert(work);
            Db.InsertMany(researchers.Select((a, i) => new WorkAuthor { WorkId = work.Id, Position = i + 1, Name = a.Metadata.Value.Name, ForeignResearcherId = a.Metadata.Value.ForeignResearcherId }).ToList());

            var workVersion = new WorkVersion { WorkId = work.Id, ForeignVersionId = id, TitleSlug = id, Title = id, Monitored = true };
            Db.Insert(workVersion);
            Db.Insert(new WorkFile { VersionId = workVersion.Id, Path = $"/papers/{id}.pdf", Size = 100, Quality = new QualityModel(Quality.PDF) });

            return work;
        }

        [Test]
        public void linked_works_should_include_shared_ones_once()
        {
            Subject.GetLinkedWorks(_hayajneh.Id).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W1", "W2");
            Subject.GetLinkedWorks(_mohd.Id).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W2", "W3", "W4");
        }

        [Test]
        public void works_and_files_of_the_home_researcher_should_not_include_shared_ones()
        {
            var files = Mocker.Resolve<MediaFileRepository>();

            Subject.GetWorks(_mohd.Id).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W3", "W4");
            files.GetFilesByResearcher(_mohd.Id).Should().HaveCount(2);

            var linked = files.GetLinkedFiles(_mohd.Id);
            linked.Should().HaveCount(3);
            linked.Single(f => f.Path == "/papers/W2.pdf").Researcher.Value.Id.Should().Be(_hayajneh.Id);
        }

        [Test]
        public void last_and_next_work_should_include_shared_ones()
        {
            var ids = new List<int> { _hayajneh.ResearcherMetadataId, _mohd.ResearcherMetadataId };

            var last = Subject.GetLastWorks(ids);
            last[_hayajneh.ResearcherMetadataId].ForeignWorkId.Should().Be("W2");
            last[_mohd.ResearcherMetadataId].ForeignWorkId.Should().Be("W2");

            var next = Subject.GetNextWorks(ids);
            next.Should().HaveCount(1);
            next[_mohd.ResearcherMetadataId].ForeignWorkId.Should().Be("W4");

            Subject.GetNextWorks(new List<int>()).Should().BeEmpty();
        }

        [Test]
        public void statistics_should_count_a_shared_work_for_each_researcher_and_name_its_home()
        {
            var repository = Mocker.Resolve<ResearcherStatisticsRepository>();

            foreach (var stats in new[] { repository.ResearcherStatistics().Where(s => s.ResearcherId == _mohd.Id).ToList(), repository.ResearcherStatistics(_mohd.Id) })
            {
                stats.Should().HaveCount(3);
                stats.Sum(s => s.SizeOnDisk).Should().Be(300);
                stats.Single(s => s.WorkId == _shared.Id).HomeResearcherId.Should().Be(_hayajneh.Id);
                stats.Where(s => s.WorkId != _shared.Id).Should().OnlyContain(s => s.HomeResearcherId == _mohd.Id);
            }

            repository.ResearcherStatistics(_hayajneh.Id).Should().HaveCount(2).And.OnlyContain(s => s.HomeResearcherId == _hayajneh.Id);
        }

        private void GivenMonitored(bool hayajneh, bool mohd)
        {
            _hayajneh.Monitored = hayajneh;
            _mohd.Monitored = mohd;
            Db.Update(_hayajneh);
            Db.Update(_mohd);
        }

        private PagingSpec<Work> Filter(string clause)
        {
            var spec = new PagingSpec<Work> { Page = 1, PageSize = 10, SortKey = "Id", SortDirection = SortDirection.Ascending };
            spec.FilterClauses.Add(clause);

            return spec;
        }

        [TestCase(false, false, "")]
        [TestCase(true, false, "W1,W2")]
        [TestCase(false, true, "W2,W3")]
        [TestCase(true, true, "W1,W2,W3")]
        public void a_work_should_be_wanted_while_any_of_its_researchers_is_monitored(bool hayajneh, bool mohd, string expected)
        {
            GivenMonitored(hayajneh, mohd);
            Db.All<WorkFile>().ForEach(f => Db.Delete(f));

            var wanted = expected.Split(',', StringSplitOptions.RemoveEmptyEntries);
            var released = new[] { "W1", "W2", "W3" };

            var missing = Subject.WorksWithoutFiles(Filter(WorkAuthorRepository.WantedSql));
            missing.Records.Select(b => b.ForeignWorkId).Should().Equal(wanted);
            missing.TotalRecords.Should().Be(wanted.Length);

            Subject.WorksWithoutFiles(Filter($"NOT {WorkAuthorRepository.WantedSql}")).Records.Select(b => b.ForeignWorkId).Should().Equal(released.Except(wanted));

            Subject.WorksBetweenDates(DateTime.UtcNow.AddDays(-50), DateTime.UtcNow, false).Select(b => b.ForeignWorkId).Should().BeEquivalentTo(wanted);
            Subject.WithMonitoredResearcher(Subject.All().Select(b => b.Id)).Should().HaveCount(wanted.Length + (mohd ? 1 : 0));
        }

        [Test]
        public void works_should_be_listed_by_the_day_found_unless_over_a_year_old_by_then()
        {
            var today = DateTime.UtcNow;

            void Found(Work work, int days, int published)
            {
                work.Added = today.AddDays(days);
                work.ReleaseDate = today.AddDays(published);
                Subject.Update(work);
            }

            var works = Subject.All().ToDictionary(b => b.ForeignWorkId);
            Found(works["W1"], -10, -300);
            Found(works["W2"], -10, -385);
            Found(works["W3"], -10, -370);
            Found(works["W4"], -60, -70);

            List<string> Listed(int from, int to, bool unmonitored) => Subject.WorksFoundBetweenDates(today.AddDays(from), today.AddDays(to), unmonitored).Select(b => b.ForeignWorkId).ToList();

            Listed(-20, 0, true).Should().BeEquivalentTo("W1", "W3");
            Listed(-70, -50, true).Should().BeEquivalentTo("W4");

            GivenMonitored(true, false);
            Listed(-20, 0, false).Should().BeEquivalentTo("W1");
        }

        [Test]
        public void works_should_be_listed_by_the_date_of_their_arxiv_version()
        {
            var today = DateTime.UtcNow;
            var copies = Db.All<WorkVersion>().ToDictionary(e => e.ForeignVersionId);

            copies["W1"].ArxivVersion = 2;
            copies["W1"].ReleaseDate = today.AddDays(-5);
            copies["W2"].ReleaseDate = today.AddDays(-5);
            copies["W3"].ArxivVersion = 3;
            copies["W3"].ReleaseDate = today.AddDays(-6);
            copies.Values.ToList().ForEach(e => Db.Update(e));

            List<string> Listed(int from, bool unmonitored) => Subject.WorksWithArxivVersionBetweenDates(today.AddDays(from), today, unmonitored).Select(b => b.ForeignWorkId).ToList();

            Listed(-10, true).Should().BeEquivalentTo("W1", "W3");
            Listed(-4, true).Should().BeEmpty();

            GivenMonitored(true, false);
            Listed(-10, false).Should().BeEquivalentTo("W1");
        }

        [Test]
        public void a_work_switched_off_should_not_be_wanted()
        {
            GivenMonitored(true, true);
            Subject.SetMonitored(new[] { _shared.Id }, false);

            Subject.WorksBetweenDates(DateTime.UtcNow.AddDays(-50), DateTime.UtcNow, false).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W1", "W3");
        }

        [Test]
        public void a_shared_work_below_the_cutoff_should_use_its_homes_quality_profile()
        {
            _hayajneh.QualityProfileId = 1;
            _mohd.QualityProfileId = 2;
            GivenMonitored(false, true);

            var below = new List<QualitiesBelowCutoff> { new QualitiesBelowCutoff(1, new[] { Quality.PDF.Id }) };
            var unmet = Subject.WorksWhereCutoffUnmet(Filter(WorkAuthorRepository.WantedSql), below);

            unmet.Records.Select(b => b.ForeignWorkId).Should().Equal("W2");
            unmet.TotalRecords.Should().Be(1);
        }

        [Test]
        public void works_with_files_should_include_shared_ones()
        {
            Subject.GetLinkedWorksWithFiles(_mohd.Id).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W2", "W3", "W4");
            Subject.GetResearcherWorksWithFiles(_mohd).Select(b => b.ForeignWorkId).Should().BeEquivalentTo("W3", "W4");
        }
    }
}
