using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Paper naming tokens (#44): installs still on Readarr's default formats get the new paper
    // defaults. The renaming setting is kept. Custom formats are left alone; their Author/Book tokens still work as aliases.
    [Migration(047)]
    public class paper_naming_format : NzbDroneMigrationBase
    {
        public const string ReadarrBookFormat = "{Book Title}/{Author Name} - {Book Title}{ (PartNumber)}";
        public const string ReadarrBookFormatWindows = "{Book Title}\\{Author Name} - {Book Title}{ (PartNumber)}";
        public const string ReadarrAuthorFolderFormat = "{Author Name}";
        public const string PaperBookFormat = "{Work ShortTitle} ({Work Year}){ (PartNumber)}";
        public const string PaperAuthorFolderFormat = "{Researcher Name}";

        protected override void MainDbUpgrade()
        {
            Execute.Sql($"UPDATE \"NamingConfig\" SET \"StandardBookFormat\" = '{PaperBookFormat}' " +
                        $"WHERE \"StandardBookFormat\" IN ('{ReadarrBookFormat}', '{ReadarrBookFormatWindows}')");

            Execute.Sql($"UPDATE \"NamingConfig\" SET \"AuthorFolderFormat\" = '{PaperAuthorFolderFormat}' " +
                        $"WHERE \"AuthorFolderFormat\" = '{ReadarrAuthorFolderFormat}'");
        }
    }
}
