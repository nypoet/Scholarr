using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class remove_goodreads_import_listsFixture : MigrationTest<remove_goodreads_import_lists>
    {
        private static object List(int id, string name, string implementation) => new
        {
            Id = id,
            Name = name,
            Implementation = implementation,
            Settings = "{}",
            ConfigContract = implementation + "Settings",
            EnableAutomaticAdd = true,
            RootFolderPath = "/library",
            ShouldMonitor = 0,
            ProfileId = 1,
            MetadataProfileId = 1,
            Tags = "[]"
        };

        [Test]
        public void should_delete_lazylibrarian_and_readarr_lists_and_their_status()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("ImportLists").Row(List(1, "LazyLibrarian", "LazyLibrarianImport"));
                c.Insert.IntoTable("ImportLists").Row(List(2, "Other instance", "ReadarrImport"));
                c.Insert.IntoTable("ImportLists").Row(List(3, "Future list", "OrcidImport"));
                c.Insert.IntoTable("ImportListStatus").Row(new { ProviderId = 1, EscalationLevel = 0 });
                c.Insert.IntoTable("ImportListStatus").Row(new { ProviderId = 3, EscalationLevel = 0 });
            });

            db.Query<List45>("SELECT \"Id\", \"Implementation\" FROM \"ImportLists\"").Select(l => l.Implementation).Should().Equal("OrcidImport");
            db.Query<Status45>("SELECT \"ProviderId\" FROM \"ImportListStatus\"").Select(s => s.ProviderId).Should().Equal(3);
        }

        private class List45
        {
            public int Id { get; set; }
            public string Implementation { get; set; }
        }

        private class Status45
        {
            public int ProviderId { get; set; }
        }
    }
}
