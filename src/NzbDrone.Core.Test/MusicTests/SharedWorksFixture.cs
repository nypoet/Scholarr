using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.AuthorStats;
using NzbDrone.Core.Books;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MusicTests
{
    // #90: a work shows and counts under every library researcher who wrote it, but its file stays
    // with its home researcher
    [TestFixture]
    public class SharedWorksFixture : DbTest<BookRepository, Book>
    {
        private Author _hayajneh;
        private Author _mohd;
        private Book _shared;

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

        private Author GivenResearcher(string id, string name)
        {
            var metadata = new AuthorMetadata { ForeignAuthorId = id, TitleSlug = id, Name = name, SortName = name, NameLastFirst = name, SortNameLastFirst = name };
            Db.Insert(metadata);

            var author = new Author { AuthorMetadataId = metadata.Id, CleanName = id, Path = "/papers/" + id };
            Db.Insert(author);
            author.Metadata = metadata;

            return author;
        }

        private Book GivenWork(string id, Author home, int days, params Author[] authors)
        {
            var work = new Book { AuthorMetadataId = home.AuthorMetadataId, ForeignBookId = id, TitleSlug = id, Title = id, CleanTitle = id, Monitored = true, ReleaseDate = DateTime.UtcNow.AddDays(days) };
            Db.Insert(work);
            Db.InsertMany(authors.Select((a, i) => new WorkAuthor { BookId = work.Id, Position = i + 1, Name = a.Metadata.Value.Name, ForeignAuthorId = a.Metadata.Value.ForeignAuthorId }).ToList());

            var edition = new Edition { BookId = work.Id, ForeignEditionId = id, TitleSlug = id, Title = id, Monitored = true };
            Db.Insert(edition);
            Db.Insert(new BookFile { EditionId = edition.Id, Path = $"/papers/{id}.pdf", Size = 100, Quality = new QualityModel(Quality.PDF) });

            return work;
        }

        [Test]
        public void linked_works_should_include_shared_ones_once()
        {
            Subject.GetLinkedBooks(_hayajneh.Id).Select(b => b.ForeignBookId).Should().BeEquivalentTo("W1", "W2");
            Subject.GetLinkedBooks(_mohd.Id).Select(b => b.ForeignBookId).Should().BeEquivalentTo("W2", "W3", "W4");
        }

        [Test]
        public void works_and_files_of_the_home_researcher_should_not_include_shared_ones()
        {
            var files = Mocker.Resolve<MediaFileRepository>();

            Subject.GetBooks(_mohd.Id).Select(b => b.ForeignBookId).Should().BeEquivalentTo("W3", "W4");
            files.GetFilesByAuthor(_mohd.Id).Should().HaveCount(2);

            var linked = files.GetLinkedFiles(_mohd.Id);
            linked.Should().HaveCount(3);
            linked.Single(f => f.Path == "/papers/W2.pdf").Author.Value.Id.Should().Be(_hayajneh.Id);
        }

        [Test]
        public void last_and_next_work_should_include_shared_ones()
        {
            var ids = new List<int> { _hayajneh.AuthorMetadataId, _mohd.AuthorMetadataId };

            var last = Subject.GetLastBooks(ids);
            last[_hayajneh.AuthorMetadataId].ForeignBookId.Should().Be("W2");
            last[_mohd.AuthorMetadataId].ForeignBookId.Should().Be("W2");

            var next = Subject.GetNextBooks(ids);
            next.Should().HaveCount(1);
            next[_mohd.AuthorMetadataId].ForeignBookId.Should().Be("W4");

            Subject.GetNextBooks(new List<int>()).Should().BeEmpty();
        }

        [Test]
        public void statistics_should_count_a_shared_work_for_each_researcher_and_name_its_home()
        {
            var repository = Mocker.Resolve<AuthorStatisticsRepository>();

            foreach (var stats in new[] { repository.AuthorStatistics().Where(s => s.AuthorId == _mohd.Id).ToList(), repository.AuthorStatistics(_mohd.Id) })
            {
                stats.Should().HaveCount(3);
                stats.Sum(s => s.SizeOnDisk).Should().Be(300);
                stats.Single(s => s.BookId == _shared.Id).HomeAuthorId.Should().Be(_hayajneh.Id);
                stats.Where(s => s.BookId != _shared.Id).Should().OnlyContain(s => s.HomeAuthorId == _mohd.Id);
            }

            repository.AuthorStatistics(_hayajneh.Id).Should().HaveCount(2).And.OnlyContain(s => s.HomeAuthorId == _hayajneh.Id);
        }

        private void GivenMonitored(bool hayajneh, bool mohd)
        {
            _hayajneh.Monitored = hayajneh;
            _mohd.Monitored = mohd;
            Db.Update(_hayajneh);
            Db.Update(_mohd);
        }

        private PagingSpec<Book> Filter(string clause)
        {
            var spec = new PagingSpec<Book> { Page = 1, PageSize = 10, SortKey = "Id", SortDirection = SortDirection.Ascending };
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
            Db.All<BookFile>().ForEach(f => Db.Delete(f));

            var wanted = expected.Split(',', StringSplitOptions.RemoveEmptyEntries);
            var released = new[] { "W1", "W2", "W3" };

            var missing = Subject.BooksWithoutFiles(Filter(WorkAuthorRepository.WantedSql));
            missing.Records.Select(b => b.ForeignBookId).Should().Equal(wanted);
            missing.TotalRecords.Should().Be(wanted.Length);

            Subject.BooksWithoutFiles(Filter($"NOT {WorkAuthorRepository.WantedSql}")).Records.Select(b => b.ForeignBookId).Should().Equal(released.Except(wanted));

            Subject.BooksBetweenDates(DateTime.UtcNow.AddDays(-50), DateTime.UtcNow, false).Select(b => b.ForeignBookId).Should().BeEquivalentTo(wanted);
            Subject.WithMonitoredAuthor(Subject.All().Select(b => b.Id)).Should().HaveCount(wanted.Length + (mohd ? 1 : 0));
        }

        [Test]
        public void works_should_be_listed_by_the_day_found_unless_over_a_year_old_by_then()
        {
            var today = DateTime.UtcNow;

            void Found(Book work, int days, int published)
            {
                work.Added = today.AddDays(days);
                work.ReleaseDate = today.AddDays(published);
                Subject.Update(work);
            }

            var works = Subject.All().ToDictionary(b => b.ForeignBookId);
            Found(works["W1"], -10, -300);
            Found(works["W2"], -10, -385);
            Found(works["W3"], -10, -370);
            Found(works["W4"], -60, -70);

            List<string> Listed(int from, int to, bool unmonitored) => Subject.BooksFoundBetweenDates(today.AddDays(from), today.AddDays(to), unmonitored).Select(b => b.ForeignBookId).ToList();

            Listed(-20, 0, true).Should().BeEquivalentTo("W1", "W3");
            Listed(-70, -50, true).Should().BeEquivalentTo("W4");

            GivenMonitored(true, false);
            Listed(-20, 0, false).Should().BeEquivalentTo("W1");
        }

        [Test]
        public void works_should_be_listed_by_the_date_of_their_arxiv_version()
        {
            var today = DateTime.UtcNow;
            var copies = Db.All<Edition>().ToDictionary(e => e.ForeignEditionId);

            copies["W1"].ArxivVersion = 2;
            copies["W1"].ReleaseDate = today.AddDays(-5);
            copies["W2"].ReleaseDate = today.AddDays(-5);
            copies["W3"].ArxivVersion = 3;
            copies["W3"].ReleaseDate = today.AddDays(-6);
            copies.Values.ToList().ForEach(e => Db.Update(e));

            List<string> Listed(int from, bool unmonitored) => Subject.BooksWithArxivVersionBetweenDates(today.AddDays(from), today, unmonitored).Select(b => b.ForeignBookId).ToList();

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

            Subject.BooksBetweenDates(DateTime.UtcNow.AddDays(-50), DateTime.UtcNow, false).Select(b => b.ForeignBookId).Should().BeEquivalentTo("W1", "W3");
        }

        [Test]
        public void a_shared_work_below_the_cutoff_should_use_its_homes_quality_profile()
        {
            _hayajneh.QualityProfileId = 1;
            _mohd.QualityProfileId = 2;
            GivenMonitored(false, true);

            var below = new List<QualitiesBelowCutoff> { new QualitiesBelowCutoff(1, new[] { Quality.PDF.Id }) };
            var unmet = Subject.BooksWhereCutoffUnmet(Filter(WorkAuthorRepository.WantedSql), below);

            unmet.Records.Select(b => b.ForeignBookId).Should().Equal("W2");
            unmet.TotalRecords.Should().Be(1);
        }

        [Test]
        public void works_with_files_should_include_shared_ones()
        {
            Subject.GetLinkedBooksWithFiles(_mohd.Id).Select(b => b.ForeignBookId).Should().BeEquivalentTo("W2", "W3", "W4");
            Subject.GetAuthorBooksWithFiles(_mohd).Select(b => b.ForeignBookId).Should().BeEquivalentTo("W3", "W4");
        }
    }
}
