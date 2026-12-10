using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class remove_calibreFixture : MigrationTest<remove_calibre>
    {
        [Test]
        public void should_keep_root_folders_and_files_without_their_calibre_columns()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("RootFolders").Row(new
                {
                    Path = "/papers",
                    Name = "Papers",
                    IsCalibreLibrary = true,
                    CalibreSettings = "{\"host\": \"localhost\"}"
                });

                c.Insert.IntoTable("BookFiles").Row(new
                {
                    EditionId = 1,
                    CalibreId = 7,
                    Part = 1,
                    IndexerFlags = 0,
                    Quality = "{\"quality\": 7}",
                    Size = 1000,
                    DateAdded = DateTime.UtcNow,
                    Path = "/papers/Paper.pdf"
                });
            });

            db.Query<Path161>("SELECT \"Path\" FROM \"RootFolders\"").Single().Path.Should().Be("/papers");
            db.Query<Path161>("SELECT \"Path\" FROM \"BookFiles\"").Single().Path.Should().Be("/papers/Paper.pdf");

            Columns(db, "RootFolders").Should().NotContain(new[] { "IsCalibreLibrary", "CalibreSettings" });
            Columns(db, "BookFiles").Should().NotContain("CalibreId");
        }

        private static string[] Columns(IDirectDataMapper db, string table)
        {
            return db.Query<Column161>($"SELECT \"name\" AS \"Name\" FROM pragma_table_info('{table}')").Select(x => x.Name).ToArray();
        }

        private class Path161
        {
            public string Path { get; set; }
        }

        private class Column161
        {
            public string Name { get; set; }
        }
    }
}
