using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using Dapper;
using FluentMigrator;
using ICSharpCode.SharpZipLib.Zip;
using NLog;
using Npgsql;
using Scholarr.Common;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Exceptions;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Backup
{
    public interface IBackupBeforeMigration
    {
        void Backup(string connectionString, DatabaseType databaseType);
    }

    // Saves a copy of the library before an update changes the database (#139). It runs before the database
    // is ready, so it reads the backup settings itself instead of using BackupService.
    public class BackupBeforeMigration : IBackupBeforeMigration
    {
        private const string DatabaseFile = "scholarr.db";

        private readonly IMakeDatabaseBackup _makeDatabaseBackup;
        private readonly IArchiveService _archiveService;
        private readonly IDiskProvider _diskProvider;
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly Logger _logger;

        public BackupBeforeMigration(IMakeDatabaseBackup makeDatabaseBackup,
                                     IArchiveService archiveService,
                                     IDiskProvider diskProvider,
                                     IAppFolderInfo appFolderInfo,
                                     Logger logger)
        {
            _makeDatabaseBackup = makeDatabaseBackup;
            _archiveService = archiveService;
            _diskProvider = diskProvider;
            _appFolderInfo = appFolderInfo;
            _logger = logger;
        }

        public void Backup(string connectionString, DatabaseType databaseType)
        {
            if (databaseType == DatabaseType.SQLite && !_diskProvider.FileExists(new SQLiteConnectionStringBuilder(connectionString).DataSource))
            {
                return;
            }

            string folder;
            int retention;

            using (var db = databaseType == DatabaseType.SQLite ? (DbConnection)new SQLiteConnection(connectionString) : new NpgsqlConnection(connectionString))
            {
                db.Open();

                var applied = AppliedMigrations(db, databaseType);

                // Nothing applied means a new, empty database
                if (applied.Empty() || KnownMigrations().All(applied.Contains))
                {
                    return;
                }

                folder = Path.Combine(_appFolderInfo.GetAppDataPath(), Setting(db, "backupfolder") ?? "Backups", "update");
                retention = int.TryParse(Setting(db, "backupretention"), out var days) ? days : 28;
            }

            try
            {
                Save(connectionString, databaseType, folder, retention);
            }
            catch (Exception ex)
            {
                throw new ScholarrStartupException(ex, "This update changes the database, but a copy of it couldn't be saved first in {0}, so nothing was changed. Make sure that folder can be written to and the disk has space, then start Scholarr again. {1}", folder, ex.Message);
            }
        }

        private void Save(string connectionString, DatabaseType databaseType, string folder, int retention)
        {
            var tempFolder = Path.Combine(_appFolderInfo.TempFolder, "scholarr_update_backup");
            var path = Path.Combine(folder, $"scholarr_backup_{DateTime.Now:yyyy.MM.dd_HH.mm.ss}.zip");

            _diskProvider.EnsureFolder(folder);
            _diskProvider.EnsureFolder(tempFolder);
            _diskProvider.EmptyFolder(tempFolder);

            // A copy made in the same second has the same name, and is replaced instead of compared with itself
            var earlier = Copies(folder).Where(f => f != path).ToList();

            try
            {
                _makeDatabaseBackup.BackupDatabase(connectionString, databaseType, tempFolder);
                _diskProvider.DeleteFile(Path.Combine(tempFolder, DatabaseFile + "-journal"));

                if (_diskProvider.FileExists(_appFolderInfo.GetConfigPath()))
                {
                    _diskProvider.CopyFile(_appFolderInfo.GetConfigPath(), Path.Combine(tempFolder, "config.xml"));
                }

                _archiveService.CreateZip(path, _diskProvider.GetFiles(tempFolder, false));
            }
            catch
            {
                _diskProvider.DeleteFile(path);
                throw;
            }
            finally
            {
                _diskProvider.DeleteFolder(tempFolder, true);
            }

            // An update that keeps failing is tried again at every start; the same copy again would fill the disk
            if (earlier.Any() && SameDatabase(earlier.Last(), path))
            {
                _diskProvider.DeleteFile(path);
                _logger.Info("The database is already saved in {0}", earlier.Last());
                return;
            }

            _logger.Info("Saved a copy of the database before updating it: {0}", path);

            foreach (var old in earlier.Where(f => _diskProvider.FileGetLastWrite(f).AddDays(retention) < DateTime.UtcNow))
            {
                _diskProvider.DeleteFile(old);
            }
        }

        private List<string> Copies(string folder)
        {
            return _diskProvider.GetFiles(folder, false)
                                .Where(f => BackupService.BackupFileRegex.IsMatch(f))
                                .OrderBy(f => _diskProvider.FileGetLastWrite(f))
                                .ToList();
        }

        private bool SameDatabase(string first, string second)
        {
            try
            {
                return Fingerprint(first) == Fingerprint(second);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Couldn't read the earlier copy {0}", first);
                return false;
            }
        }

        private static (long Size, long Crc) Fingerprint(string path)
        {
            using var zip = new ZipFile(path);
            var entry = zip.GetEntry(DatabaseFile);

            return (entry.Size, entry.Crc);
        }

        private static HashSet<long> AppliedMigrations(DbConnection db, DatabaseType databaseType)
        {
            var exists = db.ExecuteScalar<int>(databaseType == DatabaseType.SQLite ?
                "SELECT COUNT(*) FROM \"sqlite_master\" WHERE \"type\" = 'table' AND \"name\" = 'VersionInfo'" :
                "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = current_schema() AND table_name = 'VersionInfo'") > 0;

            return exists ? db.Query<long>("SELECT \"Version\" FROM \"VersionInfo\"").ToHashSet() : new HashSet<long>();
        }

        internal static IEnumerable<long> KnownMigrations()
        {
            return typeof(ScholarrMigrationBase).Assembly.GetTypes()
                                                .Where(t => typeof(ScholarrMigrationBase).IsAssignableFrom(t))
                                                .Select(t => t.GetCustomAttributes(typeof(MigrationAttribute), false).Cast<MigrationAttribute>().FirstOrDefault())
                                                .Where(a => a != null)
                                                .Select(a => a.Version);
        }

        private static string Setting(DbConnection db, string key)
        {
            return db.ExecuteScalar<string>("SELECT \"Value\" FROM \"Config\" WHERE \"Key\" = @key", new { key });
        }
    }
}
