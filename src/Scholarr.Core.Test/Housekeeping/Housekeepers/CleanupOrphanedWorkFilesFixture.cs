using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedWorkFilesFixture : DbTest<CleanupOrphanedWorkFiles, WorkFile>
    {
        [Test]
        public void should_unlink_orphaned_track_files()
        {
            var trackFile = Builder<WorkFile>.CreateNew()
                .With(h => h.Quality = new QualityModel())
                .With(h => h.EditionId = 1)
                .BuildNew();

            Db.Insert(trackFile);
            Subject.Clean();
            AllStoredModels[0].EditionId.Should().Be(0);
        }
    }
}
