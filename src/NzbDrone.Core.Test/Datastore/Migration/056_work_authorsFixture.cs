using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class work_authorsFixture : MigrationTest<work_authors>
    {
        [Test]
        public void existing_works_should_be_due_for_a_refresh()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("Books").Row(new
                {
                    AuthorMetadataId = 1,
                    ForeignBookId = "W1",
                    TitleSlug = "W1",
                    Title = "A work",
                    CleanTitle = "awork",
                    Monitored = true,
                    AnyEditionOk = true,
                    Added = DateTime.UtcNow,
                    LastInfoSync = DateTime.UtcNow,
                    Links = "[]",
                    Genres = "[]",
                    RelatedBooks = "[]",
                    Ratings = "{}"
                });
            });

            var work = db.Query<Book56>("SELECT \"LastInfoSync\", \"WorkAuthorsTruncated\" FROM \"Books\"").Single();

            work.LastInfoSync.Should().BeBefore(DateTime.UtcNow.AddDays(-60));
            work.WorkAuthorsTruncated.Should().BeFalse();
            db.Query("SELECT * FROM \"WorkAuthors\"").Should().BeEmpty();
        }

        private class Book56
        {
            public DateTime LastInfoSync { get; set; }
            public bool WorkAuthorsTruncated { get; set; }
        }
    }
}
