using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using Dapper;
using NLog;
using Npgsql;
using Scholarr.Core.Datastore;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Backup
{
    public interface IPostgresBackup
    {
        void Backup(NpgsqlConnection source, string targetDirectory);
    }

    // Writes a library on PostgreSQL to a scholarr.db, the file a normal setup has and backs up (#137)
    public class PostgresBackup : IPostgresBackup
    {
        private readonly IMigrationController _migrationController;
        private readonly Logger _logger;

        public PostgresBackup(IMigrationController migrationController, Logger logger)
        {
            _migrationController = migrationController;
            _logger = logger;
        }

        public void Backup(NpgsqlConnection source, string targetDirectory)
        {
            var target = new SQLiteConnectionStringBuilder
            {
                DataSource = Path.Combine(targetDirectory, "scholarr.db"),
                DateTimeKind = DateTimeKind.Utc,
                JournalMode = SQLiteJournalModeEnum.Truncate,
                Pooling = false,
                Version = 3
            }.ConnectionString;

            // Every table as it is at one moment, while Scholarr goes on
            using var snapshot = source.BeginTransaction(IsolationLevel.RepeatableRead);

            // The database may be older than this Scholarr, when an update is about to change it
            var version = source.ExecuteScalar<long>("SELECT MAX(\"Version\") FROM \"VersionInfo\"", transaction: snapshot);
            _migrationController.Migrate(target, new MigrationContext(MigrationType.Main, version) { Quietly = true }, DatabaseType.SQLite);

            using var copy = new SQLiteConnection(target);
            copy.Open();

            var sourceTables = source.Query<string>("SELECT table_name FROM information_schema.tables WHERE table_schema = current_schema() AND table_type = 'BASE TABLE'", transaction: snapshot).ToList();
            var targetTables = copy.Query<string>("SELECT \"name\" FROM \"sqlite_master\" WHERE \"type\" = 'table' AND \"name\" NOT LIKE 'sqlite_%'").ToList();

            ShouldBeSame("tables", sourceTables, targetTables);

            var rows = 0L;

            using (var transaction = copy.BeginTransaction())
            {
                foreach (var table in targetTables)
                {
                    rows += CopyTable(table, source, snapshot, copy);
                }

                transaction.Commit();
            }

            // Leaves out what creating the tables left behind, so that the same library gives the same file
            copy.Execute("VACUUM");

            _logger.Debug("Copied {0} records in {1} tables from PostgreSQL", rows, targetTables.Count);
        }

        private static long CopyTable(string table, NpgsqlConnection source, NpgsqlTransaction snapshot, SQLiteConnection copy)
        {
            // New tables may come with records, such as the default profiles
            copy.Execute($"DELETE FROM \"{table}\"");

            var columns = copy.Query<string>("SELECT \"name\" FROM pragma_table_info(@table)", new { table }).ToList();
            var names = string.Join(", ", columns.Select(c => $"\"{c}\""));
            var copied = 0L;

            using (var insert = copy.CreateCommand())
            {
                insert.CommandText = $"INSERT INTO \"{table}\" ({names}) VALUES ({string.Join(", ", columns.Select((_, i) => $"@p{i}"))})";
                var values = columns.Select((_, i) => insert.Parameters.Add(new SQLiteParameter($"@p{i}"))).Select(i => insert.Parameters[i]).ToList();

                using var read = new NpgsqlCommand($"SELECT * FROM \"{table}\" ORDER BY {(columns.Contains("Id") ? "\"Id\"" : "1")}", source, snapshot);
                using var reader = read.ExecuteReader();

                ShouldBeSame($"columns of {table}", Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList(), columns);

                var ordinals = columns.Select(reader.GetOrdinal).ToList();

                while (reader.Read())
                {
                    for (var i = 0; i < columns.Count; i++)
                    {
                        values[i].Value = Value(reader.GetValue(ordinals[i]));
                    }

                    insert.ExecuteNonQuery();
                    copied++;
                }
            }

            var expected = source.ExecuteScalar<long>($"SELECT COUNT(*) FROM \"{table}\"", transaction: snapshot);
            var stored = copy.ExecuteScalar<long>($"SELECT COUNT(*) FROM \"{table}\"");

            if (stored != expected)
            {
                throw new InvalidDataException($"{table} has {expected} records, but {stored} were copied");
            }

            if (columns.Contains("Id"))
            {
                KeepNextId(table, source, snapshot, copy);
            }

            return copied;
        }

        // An ID that was used before must not come back for something else, as the history still names it
        private static void KeepNextId(string table, NpgsqlConnection source, NpgsqlTransaction snapshot, SQLiteConnection copy)
        {
            var sequence = source.ExecuteScalar<string>("SELECT pg_get_serial_sequence(@table, 'Id')", new { table = $"\"{table}\"" }, snapshot);

            if (sequence != null)
            {
                var last = source.ExecuteScalar<long>($"SELECT CASE WHEN is_called THEN last_value ELSE last_value - 1 END FROM {sequence}", transaction: snapshot);

                copy.Execute("DELETE FROM \"sqlite_sequence\" WHERE \"name\" = @table", new { table });
                copy.Execute("INSERT INTO \"sqlite_sequence\" (\"name\", \"seq\") SELECT @table, MAX(@last, COALESCE(MAX(\"Id\"), 0)) FROM \"" + table + "\"", new { table, last });
            }
        }

        // SQLite saves the time zone with a date only when it is known, and Scholarr keeps them all in UTC
        private static object Value(object value)
        {
            return value is DateTime { Kind: DateTimeKind.Unspecified } date ? DateTime.SpecifyKind(date, DateTimeKind.Utc) : value;
        }

        internal static void ShouldBeSame(string what, List<string> source, List<string> target)
        {
            var different = source.Except(target).Concat(target.Except(source)).ToList();

            if (different.Any())
            {
                throw new InvalidDataException($"The {what} on PostgreSQL are not the expected ones: {string.Join(", ", different)}");
            }
        }
    }
}
