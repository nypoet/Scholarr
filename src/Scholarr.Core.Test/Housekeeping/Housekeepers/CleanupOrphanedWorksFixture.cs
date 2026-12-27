using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedWorksFixture : DbTest<CleanupOrphanedWorks, Work>
    {
        [Test]
        public void should_delete_orphaned_works()
        {
            var work = Builder<Work>.CreateNew()
                .BuildNew();

            Db.Insert(work);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_works()
        {
            var researcher = Builder<Researcher>.CreateNew()
                .With(e => e.Metadata = new ResearcherMetadata { Id = 1 })
                .BuildNew();

            Db.Insert(researcher);

            var works = Builder<Work>.CreateListOfSize(2)
                .TheFirst(1)
                .With(e => e.ResearcherMetadataId = researcher.Metadata.Value.Id)
                .BuildListOfNew();

            Db.InsertMany(works);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.ResearcherMetadataId == researcher.Metadata.Value.Id);
        }
    }
}
