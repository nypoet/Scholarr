using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentAssertions.Equivalency;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests.BookRepositoryTests
{
    [TestFixture]
    public class WorkRepositoryFixture : DbTest<WorkService, Work>
    {
        private Researcher _researcher;
        private Work _work;
        private Work _workSpecial;
        private List<Work> _works;
        private WorkRepository _workRepo;

        [SetUp]
        public void Setup()
        {
            AssertionOptions.AssertEquivalencyUsing(options =>
            {
                options.Using<DateTime>(ctx => ctx.Subject.Should().BeCloseTo(ctx.Expectation.ToUniversalTime())).WhenTypeIs<DateTime>();
                options.Using<DateTime?>(ctx => ctx.Subject.Should().BeCloseTo(ctx.Expectation.Value.ToUniversalTime())).WhenTypeIs<DateTime?>();
                return options;
            });

            _researcher = new Researcher
            {
                Name = "Alien Ant Farm",
                Monitored = true,
                ForeignResearcherId = "this is a fake id",
                Id = 1,
                ResearcherMetadataId = 1
            };

            _workRepo = Mocker.Resolve<WorkRepository>();

            _work = new Work
            {
                Title = "ANThology",
                ForeignWorkId = "1",
                TitleSlug = "1-ANThology",
                CleanTitle = "anthology",
                Researcher = _researcher,
                ResearcherMetadataId = _researcher.ResearcherMetadataId,
            };

            _workRepo.Insert(_work);
            _workRepo.Update(_work);

            _workSpecial = new Work
            {
                Title = "+",
                ForeignWorkId = "2",
                TitleSlug = "2-_",
                CleanTitle = "",
                Researcher = _researcher,
                ResearcherMetadataId = _researcher.ResearcherMetadataId
            };

            _workRepo.Insert(_workSpecial);
        }

        [Test]
        public void should_save_and_load_paper_fields()
        {
            _work.Doi = "10.3390/fi17120554";
            _work.ArxivId = "2511.02864";
            _work.VenueId = "S4210183390";
            _work.VenueName = "Future Internet";
            _work.CitationCount = 12;
            _work.IsRetracted = true;
            _work.OpenAccessStatus = "gold";
            _workRepo.Update(_work);

            var loaded = _workRepo.Get(_work.Id);

            loaded.Doi.Should().Be("10.3390/fi17120554");
            loaded.ArxivId.Should().Be("2511.02864");
            loaded.VenueId.Should().Be("S4210183390");
            loaded.VenueName.Should().Be("Future Internet");
            loaded.CitationCount.Should().Be(12);
            loaded.IsRetracted.Should().BeTrue();
            loaded.OpenAccessStatus.Should().Be("gold");
        }

        [TestCase("ANThology")]
        [TestCase("anthology")]
        [TestCase("anthology!")]
        public void should_find_work_in_db_by_title(string title)
        {
            var work = _workRepo.FindByTitle(_researcher.ResearcherMetadataId, title);

            work.Should().NotBeNull();
            work.Title.Should().Be(_work.Title);
        }

        [Test]
        public void should_find_work_in_db_by_title_all_special_characters()
        {
            var work = _workRepo.FindByTitle(_researcher.ResearcherMetadataId, "+");

            work.Should().NotBeNull();
            work.Title.Should().Be(_workSpecial.Title);
        }

        [TestCase("ANTholog")]
        [TestCase("nthology")]
        [TestCase("antholoyg")]
        [TestCase("÷")]
        public void should_not_find_work_in_db_by_incorrect_title(string title)
        {
            var work = _workRepo.FindByTitle(_researcher.ResearcherMetadataId, title);

            work.Should().BeNull();
        }

        [Test]
        public void should_not_find_work_when_two_works_have_same_name()
        {
            var works = Builder<Work>.CreateListOfSize(2)
                .All()
                .With(x => x.Id = 0)
                .With(x => x.Researcher = _researcher)
                .With(x => x.ResearcherMetadataId = _researcher.ResearcherMetadataId)
                .With(x => x.Title = "Weezer")
                .With(x => x.CleanTitle = "weezer")
                .Build();

            _workRepo.InsertMany(works);

            var work = _workRepo.FindByTitle(_researcher.ResearcherMetadataId, "Weezer");

            _workRepo.All().Should().HaveCount(4);
            work.Should().BeNull();
        }

        private void GivenMultipleWorks()
        {
            _works = Builder<Work>.CreateListOfSize(4)
                .All()
                .With(x => x.Id = 0)
                .With(x => x.Researcher = _researcher)
                .With(x => x.ResearcherMetadataId = _researcher.ResearcherMetadataId)
                .TheFirst(1)

                // next
                .With(x => x.ReleaseDate = DateTime.UtcNow.AddDays(1))
                .TheNext(1)

                // another future one
                .With(x => x.ReleaseDate = DateTime.UtcNow.AddDays(2))
                .TheNext(1)

                // most recent
                .With(x => x.ReleaseDate = DateTime.UtcNow.AddDays(-1))
                .TheNext(1)

                // an older one
                .With(x => x.ReleaseDate = DateTime.UtcNow.AddDays(-2))
                .BuildList();

            _workRepo.InsertMany(_works);
        }

        [Test]
        public void get_next_works_should_return_next_work()
        {
            GivenMultipleWorks();

            var result = _workRepo.GetNextWorks(new[] { _researcher.ResearcherMetadataId });
            result.Values.Should().BeEquivalentTo(_works.Take(1), WorkComparerOptions);
        }

        [Test]
        public void get_last_works_should_return_next_work()
        {
            GivenMultipleWorks();

            var result = _workRepo.GetLastWorks(new[] { _researcher.ResearcherMetadataId });
            result.Values.Should().BeEquivalentTo(_works.Skip(2).Take(1), WorkComparerOptions);
        }

        private EquivalencyAssertionOptions<Work> WorkComparerOptions(EquivalencyAssertionOptions<Work> opts) => opts.ComparingByMembers<Work>()
                .Excluding(ctx => ctx.SelectedMemberInfo.MemberType.IsGenericType && ctx.SelectedMemberInfo.MemberType.GetGenericTypeDefinition() == typeof(LazyLoaded<>))
                .Excluding(x => x.ResearcherId)
                .Excluding(x => x.ForeignVersionId);
    }
}
