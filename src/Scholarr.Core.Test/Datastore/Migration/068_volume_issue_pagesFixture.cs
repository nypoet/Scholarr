using System;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class volume_issue_pagesFixture : MigrationTest<volume_issue_pages>
    {
        [Test]
        public void works_should_start_without_them()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("Works").Row(new
            {
                ResearcherMetadataId = 1,
                ForeignWorkId = "W2782522152",
                TitleSlug = "W2782522152",
                Title = "Security Vulnerabilities in Bluetooth Technology",
                CleanTitle = "securityvulnerabilitiesinbluetoothtechnology",
                Monitored = true,
                AnyVersionOk = true,
                RelatedWorks = "[]",
                Added = DateTime.UtcNow
            }));

            db.Query("SELECT * FROM \"Works\" WHERE \"Volume\" IS NULL AND \"Issue\" IS NULL AND \"Pages\" IS NULL").Should().HaveCount(1);
        }
    }
}
