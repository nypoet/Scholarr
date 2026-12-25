using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class citekeyFixture : MigrationTest<citekey>
    {
        [Test]
        public void many_existing_works_should_start_without_a_key()
        {
            var db = WithMigrationTestDb(c =>
            {
                foreach (var id in new[] { "W1", "W2" })
                {
                    c.Insert.IntoTable("Books").Row(new
                    {
                        AuthorMetadataId = 1,
                        ForeignBookId = id,
                        TitleSlug = id,
                        Title = "A work",
                        CleanTitle = "awork",
                        Monitored = true,
                        AnyEditionOk = true,
                        Added = DateTime.UtcNow,
                        Links = "[]",
                        Genres = "[]",
                        RelatedBooks = "[]",
                        Ratings = "{}"
                    });
                }
            });

            db.Query("SELECT * FROM \"Books\" WHERE \"Citekey\" IS NULL").Should().HaveCount(2);
        }
    }
}
