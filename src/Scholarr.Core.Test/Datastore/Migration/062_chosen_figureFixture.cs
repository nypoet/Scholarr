using System;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class chosen_figureFixture : MigrationTest<chosen_figure>
    {
        [Test]
        public void works_should_start_with_the_automatic_choice()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("Books").Row(new
            {
                AuthorMetadataId = 1,
                ForeignBookId = "W2782522152",
                TitleSlug = "W2782522152",
                Title = "Security Vulnerabilities in Bluetooth Technology",
                CleanTitle = "securityvulnerabilitiesinbluetoothtechnology",
                Monitored = true,
                AnyEditionOk = true,
                RelatedBooks = "[]",
                Added = DateTime.UtcNow
            }));

            db.Query("SELECT * FROM \"Books\" WHERE \"Figure\" IS NULL").Should().HaveCount(1);
        }
    }
}
