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
        private Author _author;
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _author = Builder<Author>.CreateNew()
                                     .BuildNew();

            _work = Builder<Work>.CreateNew()
                .BuildNew();
        }

        private void GivenAuthor()
        {
            Db.Insert(_author);
        }

        private void GivenWork()
        {
            Db.Insert(_work);
        }

        [Test]
        public void should_delete_orphaned_items_by_author()
        {
            GivenWork();

            var history = Builder<EntityHistory>.CreateNew()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.BookId = _work.Id)
                                                  .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_delete_orphaned_items_by_work()
        {
            GivenAuthor();

            var history = Builder<EntityHistory>.CreateNew()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.AuthorId = _author.Id)
                                                  .BuildNew();
            Db.Insert(history);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_author()
        {
            GivenAuthor();
            GivenWork();

            var history = Builder<EntityHistory>.CreateListOfSize(2)
                                                  .All()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.BookId = _work.Id)
                                                  .TheFirst(1)
                                                  .With(h => h.AuthorId = _author.Id)
                                                  .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.AuthorId == _author.Id);
        }

        [Test]
        public void should_not_delete_unorphaned_data_by_work()
        {
            GivenAuthor();
            GivenWork();

            var history = Builder<EntityHistory>.CreateListOfSize(2)
                                                  .All()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .With(h => h.AuthorId = _author.Id)
                                                  .TheFirst(1)
                                                  .With(h => h.BookId = _work.Id)
                                                  .BuildListOfNew();

            Db.InsertMany(history);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.BookId == _work.Id);
        }
    }
}
