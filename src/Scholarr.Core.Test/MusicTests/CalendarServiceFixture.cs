using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    // #114: new arXiv versions and journal versions in the calendar
    [TestFixture]
    public class CalendarServiceFixture : CoreTest<CalendarService>
    {
        private static readonly DateTime Start = Day(1);
        private static readonly DateTime End = Day(31).AddHours(23);

        private Work _work;
        private List<WorkVersion> _copies;

        private static DateTime Day(int day, int month = 12) => new (2026, month, day, 0, 0, 0, DateTimeKind.Utc);

        [SetUp]
        public void Setup()
        {
            _work = new Work { Id = 5, ReleaseDate = Day(3), Added = Day(4) };
            _copies = new List<WorkVersion>();

            bool InRange(DateTime? date, DateTime from, DateTime to) => date >= from && date <= to;

            var works = Mocker.GetMock<IWorkService>();
            works.Setup(s => s.WorksBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), true))
                .Returns((DateTime from, DateTime to, bool _) => new[] { _work }.Where(w => InRange(w.ReleaseDate, from, to)).ToList());
            works.Setup(s => s.WorksFoundBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), true))
                .Returns((DateTime from, DateTime to, bool _) => new[] { _work }.Where(w => InRange(w.Added, from, to)).ToList());
            works.Setup(s => s.WorksWithArxivVersionBetweenDates(It.IsAny<DateTime>(), It.IsAny<DateTime>(), true))
                .Returns((DateTime from, DateTime to, bool _) => new[] { _work }.Where(w => _copies.Any(c => c.ArxivVersion != null && InRange(c.ReleaseDate, from, to))).ToList());
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(It.IsAny<IEnumerable<int>>())).Returns(_copies);
        }

        private void GivenArxiv(int version, DateTime date) => _copies.Add(new WorkVersion { WorkId = 5, VersionType = VersionType.Preprint, ArxivVersion = version, ReleaseDate = date });

        private void GivenJournal() => _copies.Add(new WorkVersion { WorkId = 5, VersionType = VersionType.Published, ReleaseDate = _work.ReleaseDate });

        private string Entries(bool byDateFound = false)
        {
            return string.Join(", ", Subject.GetEntries(Start, End, true, byDateFound).SelectMany(x => x.Entries).Select(e => $"{e.Type}{e.ArxivVersion} {e.Date:MM-dd}"));
        }

        [Test]
        public void should_list_a_paper_once_when_its_version_has_the_same_date()
        {
            GivenArxiv(1, Day(3).AddHours(17));

            Entries().Should().Be("Work 12-03");
        }

        [Test]
        public void should_list_a_new_arxiv_version_on_its_own_day()
        {
            GivenArxiv(3, Day(20).AddHours(16));

            Entries().Should().Be("Work 12-03, ArxivVersion3 12-20");
        }

        [Test]
        public void should_list_only_the_version_when_the_paper_is_older()
        {
            _work.ReleaseDate = Day(3, 6);
            GivenArxiv(3, Day(31).AddHours(23).AddMinutes(30));

            Entries().Should().Be("ArxivVersion3 12-31");
        }

        [Test]
        public void should_call_a_preprints_journal_version_published()
        {
            GivenArxiv(2, Day(3, 6));
            GivenJournal();

            Entries().Should().Be("Published 12-03");
        }

        [Test]
        public void should_not_call_a_paper_published_that_never_was_a_preprint()
        {
            GivenJournal();

            Entries().Should().Be("Work 12-03");
        }

        [Test]
        public void should_list_by_day_found_only_versions_from_after_that_day()
        {
            GivenArxiv(3, Day(20));
            GivenJournal();

            Entries(true).Should().Be("Found 12-04, ArxivVersion3 12-20");

            _work.ReleaseDate = Day(9);
            _work.Added = Day(5);
            _copies[0].ReleaseDate = Day(4);

            Entries(true).Should().Be("Found 12-05, Published 12-09");
        }
    }
}
