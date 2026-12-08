using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class provider_recordsFixture : MigrationTest<provider_records>
    {
        [Test]
        public void existing_books_should_have_no_other_sources()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("Books").Row(new
            {
                AuthorMetadataId = 1,
                ForeignBookId = "W1",
                TitleSlug = "W1",
                Title = "A work",
                CleanTitle = "awork",
                Monitored = true,
                AnyEditionOk = true,
                Added = DateTime.UtcNow,
                Links = "[]",
                Genres = "[]",
                RelatedBooks = "[]",
                Ratings = "{}"
            }));

            db.Query<Book43>("SELECT \"MetadataSources\" FROM \"Books\"").Single().MetadataSources.Should().Be("{}");
        }

        [Test]
        public void should_add_an_empty_provider_records_table()
        {
            var db = WithMigrationTestDb();

            db.Query<Record43>("SELECT \"Provider\", \"Identifier\", \"Found\", \"Checked\", \"ReleaseDate\", \"WorkType\", \"Overview\", \"Publisher\", \"PageCount\" FROM \"ProviderRecords\"")
                .Should().BeEmpty();
        }

        private class Book43
        {
            public string MetadataSources { get; set; }
        }

        private class Record43
        {
            public string Provider { get; set; }
            public string Identifier { get; set; }
            public bool Found { get; set; }
            public DateTime Checked { get; set; }
            public DateTime? ReleaseDate { get; set; }
            public string WorkType { get; set; }
            public string Overview { get; set; }
            public string Publisher { get; set; }
            public int PageCount { get; set; }
        }
    }
}
