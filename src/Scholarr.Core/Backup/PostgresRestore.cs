using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using Dapper;
using NLog;
using Npgsql;
using NpgsqlTypes;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Backup
{
    public interface IPostgresRestore
    {
        void Restore(string connectionString);
    }

    // Puts the library of a backup into PostgreSQL when Scholarr starts (#147). PostgreSQL either finishes the
    // whole exchange or undoes it, so the old library stays when anything fails, even a power cut.
    public class PostgresRestore : IPostgresRestore
    {
        private readonly IMigrationController _migrationController;
        private readonly IDiskProvider _diskProvider;
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly Logger _logger;

        public PostgresRestore(IMigrationController migrationController, IDiskProvider diskProvider, IAppFolderInfo appFolderInfo, Logger logger)
        {
            _migrationController = migrationController;
            _diskProvider = diskProvider;
            _appFolderInfo = appFolderInfo;
            _logger = logger;
        }

        public static string FailedPath(IAppFolderInfo appFolderInfo)
        {
            return appFolderInfo.GetDatabaseRestore() + ".failed";
        }

        public void Restore(string connectionString)
        {
            var path = _appFolderInfo.GetDatabaseRestore();

            if (!_diskProvider.FileExists(path))
            {
                return;
            }

            _logger.Info("Restoring the library from a backup");

            try
            {
                Exchange(path, connectionString);
            }
            catch (NpgsqlException ex) when (ex is not PostgresException)
            {
                // The connection was lost; the file stays, so the next start tries again
                throw;
            }
            catch (Exception ex)
            {
                var failed = FailedPath(_appFolderInfo);

                _diskProvider.MoveFile(path, failed, true);
                DeleteJournal(path);
                _logger.Error(ex, "Couldn't restore the backup, so your library is as it was before. The backup is kept in {0}", failed);

                return;
            }

            // Only now, so that a restore that was cut off is done again
            _diskProvider.DeleteFile(path);
            DeleteJournal(path);
            _diskProvider.DeleteFile(FailedPath(_appFolderInfo));
        }

        // SQLite would apply a journal that is left behind to the next backup put in this place
        private void DeleteJournal(string path)
        {
            _diskProvider.DeleteFile(path + "-journal");
        }

        private void Exchange(string path, string connectionString)
        {
            LibraryFile.ShouldBeRestorable(path);

            var file = new SQLiteConnectionStringBuilder
            {
                DataSource = path,
                DateTimeKind = DateTimeKind.Utc,
                JournalMode = SQLiteJournalModeEnum.Truncate,
                Pooling = false,
                Version = 3
            }.ConnectionString;

            // A backup from an older Scholarr first gets the updates it missed
            _migrationController.Migrate(file, new MigrationContext(MigrationType.Main) { Quietly = true }, DatabaseType.SQLite);

            using var source = new SQLiteConnection(file);
            source.Open();
            RemoveBrokenLinks(source);

            using var target = new NpgsqlConnection(connectionString);
            target.Open();
            using var transaction = target.BeginTransaction();

            var columns = target.Query<(string Table, string Name, string Type)>(
                "SELECT c.table_name, c.column_name, c.data_type FROM information_schema.columns c " +
                "JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name " +
                "WHERE c.table_schema = current_schema() AND t.table_type = 'BASE TABLE' ORDER BY c.table_name, c.ordinal_position",
                transaction: transaction).ToLookup(c => c.Table);

            // A table that points at other tables comes after them
            var pointing = target.Query<string>("SELECT table_name FROM information_schema.table_constraints WHERE table_schema = current_schema() AND constraint_type = 'FOREIGN KEY'", transaction: transaction).ToHashSet();
            var tables = columns.Select(c => c.Key).OrderBy(pointing.Contains).ToList();

            PostgresBackup.ShouldBeSame("tables", tables, source.Query<string>("SELECT \"name\" FROM \"sqlite_master\" WHERE \"type\" = 'table' AND \"name\" NOT LIKE 'sqlite_%'").ToList());

            target.Execute($"TRUNCATE {string.Join(", ", tables.Select(t => $"\"{t}\""))}", transaction: transaction);

            var rows = tables.Sum(t => CopyTable(t, columns[t].Select(c => (c.Name, c.Type)).ToList(), source, target, transaction));

            transaction.Commit();

            _logger.Info("Restored the library: {0} records", rows);
        }

        private static long CopyTable(string table, List<(string Name, string Type)> columns, SQLiteConnection source, NpgsqlConnection target, NpgsqlTransaction transaction)
        {
            PostgresBackup.ShouldBeSame($"columns of {table}", columns.Select(c => c.Name).ToList(), source.Query<string>("SELECT \"name\" FROM pragma_table_info(@table)", new { table }).ToList());

            using (var read = source.CreateCommand())
            {
                // Dates as they were written, since SQLite has no type for them
                read.CommandText = $"SELECT {string.Join(", ", columns.Select(c => c.Type.StartsWith("timestamp") ? $"CAST(\"{c.Name}\" AS TEXT)" : $"\"{c.Name}\""))} FROM \"{table}\"";

                using var reader = read.ExecuteReader();
                using var writer = target.BeginBinaryImport($"COPY \"{table}\" ({string.Join(", ", columns.Select(c => $"\"{c.Name}\""))}) FROM STDIN (FORMAT BINARY)");

                while (reader.Read())
                {
                    writer.StartRow();

                    for (var i = 0; i < columns.Count; i++)
                    {
                        Write(writer, reader.GetValue(i), columns[i].Type);
                    }
                }

                writer.Complete();
            }

            var expected = source.ExecuteScalar<long>($"SELECT COUNT(*) FROM \"{table}\"");
            var stored = target.ExecuteScalar<long>($"SELECT COUNT(*) FROM \"{table}\"", transaction: transaction);

            if (stored != expected)
            {
                throw new InvalidDataException($"{table} has {expected} records, but {stored} were restored");
            }

            if (columns.Any(c => c.Name == "Id"))
            {
                RestoreNextId(table, source, target, transaction);
            }

            return stored;
        }

        // An ID that was used before must not come back for something else, as the history still names it
        private static void RestoreNextId(string table, SQLiteConnection source, NpgsqlConnection target, NpgsqlTransaction transaction)
        {
            var sequence = target.ExecuteScalar<string>("SELECT pg_get_serial_sequence(@table, 'Id')", new { table = $"\"{table}\"" }, transaction);

            if (sequence != null)
            {
                var last = source.ExecuteScalar<long>($"SELECT MAX(COALESCE((SELECT MAX(\"Id\") FROM \"{table}\"), 0), COALESCE((SELECT \"seq\" FROM \"sqlite_sequence\" WHERE \"name\" = @table), 0))", new { table });

                // Unlike setval, this is undone with the rest
                target.Execute($"ALTER SEQUENCE {sequence} RESTART WITH {Math.Max(last, 0) + 1}", transaction: transaction);
            }
        }

        private void RemoveBrokenLinks(SQLiteConnection source)
        {
            // SQLite may keep a link to something that is gone, and PostgreSQL refuses it
            var broken = source.Query("PRAGMA foreign_key_check").Select(r => ((string)r.table, (long)r.rowid)).Distinct().ToList();

            foreach (var (table, id) in broken)
            {
                source.Execute($"DELETE FROM \"{table}\" WHERE rowid = @id", new { id });
            }

            if (broken.Any())
            {
                _logger.Info("Left out {0} links to works or collections that no longer exist", broken.Count);
            }
        }

        private static void Write(NpgsqlBinaryImporter writer, object value, string type)
        {
            if (value is null or DBNull)
            {
                writer.WriteNull();
                return;
            }

            switch (type)
            {
                case "boolean":
                    writer.Write(Convert.ToBoolean(value, CultureInfo.InvariantCulture), NpgsqlDbType.Boolean);
                    break;
                case "integer":
                    writer.Write(Convert.ToInt32(value, CultureInfo.InvariantCulture), NpgsqlDbType.Integer);
                    break;
                case "bigint":
                    writer.Write(Convert.ToInt64(value, CultureInfo.InvariantCulture), NpgsqlDbType.Bigint);
                    break;
                case "double precision":
                    writer.Write(Convert.ToDouble(value, CultureInfo.InvariantCulture), NpgsqlDbType.Double);
                    break;
                case "timestamp with time zone":
                    writer.Write(DateTime.Parse((string)value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal), NpgsqlDbType.TimestampTz);
                    break;
                case "text":
                case "character varying":
                    writer.Write(Convert.ToString(value, CultureInfo.InvariantCulture), NpgsqlDbType.Text);
                    break;
                default:
                    throw new InvalidDataException($"A column of type {type} can't be restored");
            }
        }
    }
}
