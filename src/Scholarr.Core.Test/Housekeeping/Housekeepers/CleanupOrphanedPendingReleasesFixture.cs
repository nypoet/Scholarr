using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Download.Pending;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedPendingReleasesFixture : DbTest<CleanupOrphanedPendingReleases, PendingRelease>
    {
        [Test]
        public void should_delete_orphaned_pending_items()
        {
            var pendingRelease = Builder<PendingRelease>.CreateNew()
                .With(h => h.ParsedWorkInfo = new ParsedWorkInfo())
                .With(h => h.Release = new ReleaseInfo())
                .BuildNew();

            Db.Insert(pendingRelease);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_pending_items()
        {
            var researcher = Builder<Researcher>.CreateNew().BuildNew();

            Db.Insert(researcher);

            var pendingRelease = Builder<PendingRelease>.CreateNew()
                .With(h => h.ResearcherId = researcher.Id)
                .With(h => h.ParsedWorkInfo = new ParsedWorkInfo())
                .With(h => h.Release = new ReleaseInfo())
                .BuildNew();

            Db.Insert(pendingRelease);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }
    }
}
