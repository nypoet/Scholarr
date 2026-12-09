using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class version_copiesFixture : MigrationTest<version_copies>
    {
        [Test]
        public void should_add_copy_fields_with_unknown_closed_defaults()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("Editions").Row(new
                {
                    BookId = 1,
                    ForeignEditionId = "W1",
                    Title = "Work 1",
                    TitleSlug = "W1",
                    Images = "[]",
                    Links = "[]",
                    Monitored = true,
                    ManualAdd = false
                });
            });

            var version = db.Query<Version49>("SELECT \"ForeignEditionId\", \"VersionType\", \"ArxivVersion\", \"PdfUrl\", \"License\", \"IsOpenAccess\" FROM \"Editions\"").Single();

            version.ForeignEditionId.Should().Be("W1");
            version.VersionType.Should().Be(0);
            version.ArxivVersion.Should().BeNull();
            version.PdfUrl.Should().BeNull();
            version.License.Should().BeNull();
            version.IsOpenAccess.Should().BeFalse();
        }

        private class Version49
        {
            public string ForeignEditionId { get; set; }
            public int VersionType { get; set; }
            public int? ArxivVersion { get; set; }
            public string PdfUrl { get; set; }
            public string License { get; set; }
            public bool IsOpenAccess { get; set; }
        }
    }
}
