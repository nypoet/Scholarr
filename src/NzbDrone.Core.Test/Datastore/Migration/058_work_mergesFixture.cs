using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class work_mergesFixture : MigrationTest<work_merges>
    {
        [Test]
        public void should_start_with_no_merges()
        {
            WithMigrationTestDb().Query("SELECT * FROM \"WorkMerges\"").Should().BeEmpty();
        }
    }
}
