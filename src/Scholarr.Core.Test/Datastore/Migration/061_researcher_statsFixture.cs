using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class researcher_statsFixture : MigrationTest<researcher_stats>
    {
        [Test]
        public void numbers_should_be_empty_until_the_next_refresh()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("AuthorMetadata").Row(new
            {
                ForeignAuthorId = "A5059809226",
                TitleSlug = "A5059809226",
                Name = "Thaier Hayajneh",
                SortName = "thaier hayajneh",
                NameLastFirst = "Hayajneh, Thaier",
                SortNameLastFirst = "hayajneh, thaier",
                Status = 0,
                Images = "[]",
                Aliases = "[]"
            }));

            db.Query("SELECT * FROM \"AuthorMetadata\" WHERE \"CitationCount\" IS NULL AND \"HIndex\" IS NULL AND \"I10Index\" IS NULL").Should().HaveCount(1);
        }
    }
}
