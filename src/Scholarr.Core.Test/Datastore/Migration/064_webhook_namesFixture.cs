using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.Serializer;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Notifications.Webhook;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class webhook_namesFixture : MigrationTest<webhook_names>
    {
        [Test]
        public void webhooks_should_keep_the_names_they_sent()
        {
            var db = WithMigrationTestDb(c =>
            {
                foreach (var implementation in new[] { "Webhook", "Discord" })
                {
                    c.Insert.IntoTable("Notifications").Row(new
                    {
                        Name = implementation,
                        Implementation = implementation,
                        ConfigContract = implementation + "Settings",
                        Settings = "{\"url\":\"http://example.org/hook\",\"method\":2}",
                        OnGrab = true,
                        OnUpgrade = true,
                        OnRename = true,
                        OnReleaseImport = true,
                        OnHealthIssue = false,
                        IncludeHealthWarnings = false,
                        OnDownloadFailure = false,
                        OnImportFailure = false,
                        OnAuthorAdded = false,
                        OnAuthorDelete = false,
                        OnBookDelete = false,
                        OnBookFileDelete = false,
                        OnBookFileDeleteForUpgrade = false,
                        OnApplicationUpdate = false
                    });
                }
            });

            var rows = db.Query<Notification172>("SELECT \"Name\", \"Settings\" FROM \"Notifications\"").ToDictionary(n => n.Name, n => n.Settings);
            var settings = Json.Deserialize<WebhookSettings>(rows["Webhook"]);

            settings.Names.Should().Be((int)WebhookNames.Readarr);
            settings.Url.Should().Be("http://example.org/hook");
            settings.Method.Should().Be((int)WebhookMethod.PUT);
            rows["Discord"].Should().NotContain("names");
        }

        private class Notification172
        {
            public string Name { get; set; }
            public string Settings { get; set; }
        }
    }
}
