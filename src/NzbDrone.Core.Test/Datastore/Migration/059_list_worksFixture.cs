using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class list_worksFixture : MigrationTest<list_works>
    {
        [Test]
        public void existing_researchers_should_list_all_their_works()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("Authors").Row(new
            {
                AuthorMetadataId = 1,
                CleanName = "thaierhayajneh",
                Path = "/library/Thaier Hayajneh",
                Monitored = true,
                MonitorNewItems = 0,
                QualityProfileId = 1,
                MetadataProfileId = 1,
                Added = DateTime.UtcNow
            }));

            db.Query("SELECT * FROM \"Authors\" WHERE \"ListWorks\" = 0").Should().HaveCount(1);
        }
    }
}
