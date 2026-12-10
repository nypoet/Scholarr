using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Calibre is gone (#60): root folders are plain folders and files have no Calibre book ID.
    // A root folder that was a Calibre library keeps its path and is scanned as a plain folder.
    [Migration(161)]
    public class remove_calibre : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Delete.Column("IsCalibreLibrary").FromTable("RootFolders");
            Delete.Column("CalibreSettings").FromTable("RootFolders");
            Delete.Column("CalibreId").FromTable("BookFiles");
        }
    }
}
