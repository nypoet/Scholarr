using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class paper_naming_formatFixture : MigrationTest<paper_naming_format>
    {
        private Naming47 Migrate(string bookFormat, string folderFormat)
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("NamingConfig").Row(new
                {
                    ReplaceIllegalCharacters = true,
                    RenameBooks = true,
                    StandardBookFormat = bookFormat,
                    AuthorFolderFormat = folderFormat
                });
            });

            return db.Query<Naming47>("SELECT \"StandardBookFormat\", \"AuthorFolderFormat\" FROM \"NamingConfig\"").Single();
        }

        [TestCase("{Book Title}/{Author Name} - {Book Title}{ (PartNumber)}")]
        [TestCase("{Book Title}\\{Author Name} - {Book Title}{ (PartNumber)}")]
        public void should_switch_readarr_defaults_to_the_paper_defaults(string readarrFormat)
        {
            var naming = Migrate(readarrFormat, "{Author Name}");

            naming.StandardBookFormat.Should().Be("{Work ShortTitle} ({Work Year}){ (PartNumber)}");
            naming.AuthorFolderFormat.Should().Be("{Researcher Name}");
        }

        [Test]
        public void should_keep_custom_formats()
        {
            var naming = Migrate("{Author Name} - {Book Title}{ (PartNumber)}", "{Author SortName}");

            naming.StandardBookFormat.Should().Be("{Author Name} - {Book Title}{ (PartNumber)}");
            naming.AuthorFolderFormat.Should().Be("{Author SortName}");
        }

        private class Naming47
        {
            public string StandardBookFormat { get; set; }
            public string AuthorFolderFormat { get; set; }
        }
    }
}
