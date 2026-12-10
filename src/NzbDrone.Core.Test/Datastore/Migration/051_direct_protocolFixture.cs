using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class direct_protocolFixture : MigrationTest<direct_protocol>
    {
        [Test]
        public void should_turn_direct_on_and_keep_the_preferred_protocol()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("DelayProfiles").Row(new
                {
                    EnableUsenet = true,
                    EnableTorrent = true,
                    PreferredProtocol = 2,
                    UsenetDelay = 60,
                    TorrentDelay = 0,
                    Order = 5,
                    Tags = "[]"
                });
            });

            var profiles = db.Query<Delay51>("SELECT \"EnableDirect\", \"DirectDelay\", \"PreferredProtocol\", \"Order\" FROM \"DelayProfiles\"");

            profiles.Should().HaveCountGreaterThan(1).And.OnlyContain(p => p.EnableDirect && p.DirectDelay == 0);
            profiles.Single(p => p.Order == 5).PreferredProtocol.Should().Be(2);
        }

        [Test]
        public void should_add_the_open_access_indexer_and_direct_client_turned_on()
        {
            var db = WithMigrationTestDb();

            var indexer = db.Query<Provider51>("SELECT \"Name\", \"Implementation\", \"ConfigContract\", \"EnableRss\", \"EnableAutomaticSearch\", \"EnableInteractiveSearch\" FROM \"Indexers\"").Single();
            indexer.Name.Should().Be("Open Access");
            indexer.Implementation.Should().Be("OpenAccess");
            indexer.ConfigContract.Should().Be("OpenAccessSettings");
            indexer.EnableRss.Should().BeTrue();
            indexer.EnableAutomaticSearch.Should().BeTrue();
            indexer.EnableInteractiveSearch.Should().BeTrue();

            var client = db.Query<Provider51>("SELECT \"Name\", \"Implementation\", \"ConfigContract\", \"Enable\" FROM \"DownloadClients\"").Single();
            client.Name.Should().Be("Direct");
            client.Implementation.Should().Be("Direct");
            client.ConfigContract.Should().Be("DirectSettings");
            client.Enable.Should().BeTrue();
        }

        [Test]
        public void should_not_add_them_twice()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("Indexers").Row(new { Name = "My open access", Implementation = "OpenAccess", Settings = "{}", ConfigContract = "OpenAccessSettings", EnableRss = false, EnableAutomaticSearch = false, EnableInteractiveSearch = false, Priority = 25 });
            });

            db.Query<Provider51>("SELECT \"Name\" FROM \"Indexers\"").Select(i => i.Name).Should().Equal("My open access");
        }

        private class Delay51
        {
            public bool EnableDirect { get; set; }
            public int DirectDelay { get; set; }
            public int PreferredProtocol { get; set; }
            public int Order { get; set; }
        }

        private class Provider51
        {
            public string Name { get; set; }
            public string Implementation { get; set; }
            public string ConfigContract { get; set; }
            public bool Enable { get; set; }
            public bool EnableRss { get; set; }
            public bool EnableAutomaticSearch { get; set; }
            public bool EnableInteractiveSearch { get; set; }
        }
    }
}
