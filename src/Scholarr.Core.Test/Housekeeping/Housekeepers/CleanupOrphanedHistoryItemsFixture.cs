using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.History;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedHistoryItemsFixture : DbTest<CleanupOrphanedHistoryItems, EntityHistory>
    {
        private Researcher _researcher;
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>.CreateNew()
                                     .BuildNew();

            _work = Builder<Work>.CreateNew()
                .BuildNew();
        }

        private void GivenResearcher()
        {
            Db.Insert(_researcher);
        }

        private void GivenWork()
        {
            Db.Insert(_work);
        }

        [Test]
        public void should_delete_orphaned_items_by_researcher()
        {
            GivenWork();

            var history = Builder<EntityHistory>.CreateNew()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.WorkId = _work.Id)
                                                  .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_delete_orphaned_items_by_work()
        {
            GivenResearcher();

            var history = Builder<EntityHistory>.CreateNew()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.ResearcherId = _researcher.Id)
                                                  .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_researcher()
        {
            GivenResearcher();
            GivenWork();

            var history = Builder<EntityHistory>.CreateListOfSize(2)
                                                  .All()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.WorkId = _work.Id)
                                                  .TheFirst(1)
                                                  .With(h => h.ResearcherId = _researcher.Id)
                                                  .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.ResearcherId == _researcher.Id);
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_work()
        {
            GivenResearcher();
            GivenWork();

            var history = Builder<EntityHistory>.CreateListOfSize(2)
                                                  .All()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.ResearcherId = _researcher.Id)
                                                  .TheFirst(1)
                                                  .With(h => h.WorkId = _work.Id)
                                                  .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.WorkId == _work.Id);
        }
    }
}
