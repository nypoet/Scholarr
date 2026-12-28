using System.Data.SQLite;
using System.Linq;
using System.Net;
using Dapper;

namespace Scholarr.Core.Backup
{
    public static class LibraryFile
    {
        // Refuses a file that can't be restored while the library is still untouched (#147)
        public static void ShouldBeRestorable(string path)
        {
            long version;

            try
            {
                using var db = new SQLiteConnection(new SQLiteConnectionStringBuilder { DataSource = path, FailIfMissing = true, Pooling = false, ReadOnly = true }.ConnectionString);
                db.Open();

                if (db.ExecuteScalar<string>("PRAGMA quick_check(1)") != "ok" ||
                    db.ExecuteScalar<int>("SELECT COUNT(*) FROM \"sqlite_master\" WHERE \"type\" = 'table' AND \"name\" IN ('VersionInfo', 'Config')") != 2)
                {
                    throw NotALibrary();
                }

                version = db.ExecuteScalar<long>("SELECT MAX(\"Version\") FROM \"VersionInfo\"");
            }
            catch (SQLiteException)
            {
                throw NotALibrary();
            }

            if (version > BackupBeforeMigration.KnownMigrations().Max())
            {
                throw new RestoreBackupFailedException(HttpStatusCode.BadRequest, "This backup was made by a newer Scholarr. Update Scholarr first, then restore it. Nothing was changed.");
            }
        }

        private static RestoreBackupFailedException NotALibrary()
        {
            return new RestoreBackupFailedException(HttpStatusCode.BadRequest, "This is not a Scholarr library, or the file is damaged. Nothing was changed.");
        }
    }
}
