using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class best_available_versionFixture : MigrationTest<best_available_version>
    {
        [Test]
        public void every_work_should_take_the_best_available_version()
        {
            var db = WithMigrationTestDb(c =>
            {
                foreach (var (id, anyEditionOk) in new[] { ("W1", false), ("W2", true) })
                {
                    c.Insert.IntoTable("Books").Row(new
                    {
                        AuthorMetadataId = 1,
                        ForeignBookId = id,
                        TitleSlug = id,
                        Title = "A work",
                        CleanTitle = "awork",
                        Monitored = true,
                        AnyEditionOk = anyEditionOk,
                        Added = System.DateTime.UtcNow,
                        Links = "[]",
                        Genres = "[]",
                        RelatedBooks = "[]",
                        Ratings = "{}"
                    });
                }
            });

            db.Query<Book52>("SELECT \"AnyEditionOk\" FROM \"Books\"").Should().HaveCount(2).And.OnlyContain(x => x.AnyEditionOk);
        }

        private class Book52
        {
            public bool AnyEditionOk { get; set; }
        }
    }
}
