using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class remove_retagFixture : MigrationTest<remove_retag>
    {
        [Test]
        public void should_remove_retag_notifications_settings_and_history()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("Notifications").Row(new
                {
                    Name = "Webhook",
                    OnGrab = true,
                    Settings = "{}",
                    Implementation = "Webhook",
                    OnUpgrade = false,
                    OnRename = false,
                    OnReleaseImport = true,
                    OnHealthIssue = false,
                    IncludeHealthWarnings = false,
                    OnDownloadFailure = false,
                    OnImportFailure = false,
                    OnBookRetag = true,
                    OnAuthorDelete = false,
                    OnBookDelete = false,
                    OnBookFileDelete = false,
                    OnBookFileDeleteForUpgrade = false,
                    OnApplicationUpdate = false,
                    OnAuthorAdded = false
                });

                foreach (var key in new[] { "writeaudiotags", "embedmetadata", "chmodfolder" })
                {
                    c.Insert.IntoTable("Config").Row(new { Key = key, Value = "x" });
                }

                foreach (var eventType in new[] { 3, 9 })
                {
                    c.Insert.IntoTable("History").Row(new
                    {
                        SourceTitle = "Paper.pdf",
                        Date = DateTime.UtcNow,
                        Quality = "{}",
                        Data = "{}",
                        EventType = eventType,
                        AuthorId = 1,
                        BookId = 1
                    });
                }
            });

            db.Query<Row162>("SELECT \"Name\" FROM \"Notifications\"").Single().Name.Should().Be("Webhook");
            db.Query<Row162>("SELECT \"name\" AS \"Name\" FROM pragma_table_info('Notifications')").Select(x => x.Name).Should().NotContain("OnBookRetag");
            db.Query<Row162>("SELECT \"Key\" AS \"Name\" FROM \"Config\"").Select(x => x.Name).Should().BeEquivalentTo("chmodfolder");
            db.Query<Row162>("SELECT CAST(\"EventType\" AS TEXT) AS \"Name\" FROM \"History\"").Select(x => x.Name).Should().BeEquivalentTo("3");
        }

        private class Row162
        {
            public string Name { get; set; }
        }
    }
}
