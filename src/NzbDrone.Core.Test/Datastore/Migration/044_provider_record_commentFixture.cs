using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class provider_record_commentFixture : MigrationTest<provider_record_comment>
    {
        [Test]
        public void existing_answers_should_have_no_comment()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("ProviderRecords").Row(new
            {
                Provider = "Crossref",
                Identifier = "10.1/a",
                Found = true,
                Checked = System.DateTime.UtcNow,
                PageCount = 0
            }));

            db.Query<Record44>("SELECT \"Identifier\", \"Comment\" FROM \"ProviderRecords\"").Should().ContainSingle(r => r.Identifier == "10.1/a" && r.Comment == null);
        }

        private class Record44
        {
            public string Identifier { get; set; }
            public string Comment { get; set; }
        }
    }
}
