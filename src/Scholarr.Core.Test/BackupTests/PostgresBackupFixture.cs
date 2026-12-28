using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using Dapper;
using FluentAssertions;
using Npgsql;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Exceptions;
using Scholarr.Common.Extensions;
using Scholarr.Core.Backup;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Datastore.Migration.Framework;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Profiles.Delay;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.BackupTests
{
    // Only for the tests on PostgreSQL; the normal file has its own way (#137)
    [TestFixture]
    public class PostgresBackupFixture : DbTest
    {
        private string _folder;

        private string File => Path.Combine(_folder, "scholarr.db");

        [SetUp]
        public void Setup()
        {
            if (Db.DatabaseType != DatabaseType.PostgreSQL)
            {
                Assert.Ignore("Not running on PostgreSQL");
            }

            _folder = Path.Combine(TestFolderInfo.GetAppDataPath(), "backup");
            Directory.CreateDirectory(_folder);
            Mocker.SetConstant<IPostgresBackup>(Mocker.Resolve<PostgresBackup>());
        }

        private IMainDatabase Copy()
        {
            return new MainDatabase(new Database("copy", () =>
            {
                var db = new SQLiteConnection(new SQLiteConnectionStringBuilder { DataSource = File, DateTimeKind = DateTimeKind.Utc, Pooling = false }.ConnectionString);
                db.Open();
                return db;
            }));
        }

        private List<T> Read<T>(IMainDatabase database)
            where T : ModelBase, new()
        {
            return new BasicRepository<T>(database, null).All().ToList();
        }

        private void Backup()
        {
            Mocker.Resolve<MakeDatabaseBackup>().BackupDatabase(Mocker.Resolve<IMainDatabase>(), _folder);
        }

        [Test]
        public void should_copy_every_record_as_it_is()
        {
            var main = Mocker.Resolve<IMainDatabase>();
            new BasicRepository<Work>(main, Mocker.Resolve<IEventAggregator>()).InsertMany(new List<Work>
            {
                new ()
                {
                    ForeignWorkId = "W1", TitleSlug = "w1", Title = "Søurce—destination \"obfuscation\" 'in' wireless\nnetworks 無線", CleanTitle = "x",
                    ReleaseDate = new DateTime(2018, 7, 19, 1, 2, 3, DateTimeKind.Utc), Monitored = true, Genres = new List<string> { "a", "b" },
                    Links = new List<Links> { new () { Url = "https://doi.org/10.3390/jsan7030028", Name = "DOI" } }, Ratings = new Ratings { Votes = 3, Value = 4.25m }
                },
                new () { ForeignWorkId = "W2", TitleSlug = "w2", Title = "No date", CleanTitle = "nodate" }
            });

            Backup();

            using var copy = new SQLiteConnection($"Data Source={File}");
            copy.ExecuteScalar<string>("SELECT CAST(\"ReleaseDate\" AS TEXT) FROM \"Works\" WHERE \"Id\" = 1").Should().Be("2018-07-19 01:02:03Z");
            copy.ExecuteScalar<string>("PRAGMA integrity_check").Should().Be("ok");

            Read<Work>(Copy()).Should().HaveCount(2).And.BeEquivalentTo(Read<Work>(main), o => o.IncludingAllDeclaredProperties().Excluding(w => w.Researcher).Excluding(w => w.ResearcherMetadata).Excluding(w => w.Versions).Excluding(w => w.WorkFiles).Excluding(w => w.CollectionLinks));
            Read<DelayProfile>(Copy()).Should().NotBeEmpty().And.BeEquivalentTo(Read<DelayProfile>(main));
        }

        [Test]
        public void should_give_the_same_file_for_the_same_library()
        {
            Backup();
            var first = System.IO.File.ReadAllBytes(File);
            System.IO.File.Delete(File);

            Backup();

            System.IO.File.ReadAllBytes(File).Should().Equal(first);
        }

        [Test]
        public void should_refuse_a_database_that_is_not_as_expected()
        {
            using (var db = Mocker.Resolve<IMainDatabase>().OpenConnection())
            {
                db.Execute("ALTER TABLE \"Tags\" ADD COLUMN \"Extra\" text");
            }

            FluentActions.Invoking(Backup).Should().Throw<InvalidDataException>().WithMessage("*Tags*Extra*");
        }

        [Test]
        public void should_save_the_library_before_an_update()
        {
            var connection = GivenOlderDatabase();

            Subject().Backup(connection, DatabaseType.PostgreSQL);
            Subject().Backup(connection, DatabaseType.PostgreSQL);

            var zip = Directory.GetFiles(Path.Combine(TestFolderInfo.GetAppDataPath(), "Backups", "update")).Should().ContainSingle().Subject;
            Mocker.Resolve<Common.ArchiveService>().Extract(zip, _folder);

            using var copy = new SQLiteConnection($"Data Source={File}");
            copy.ExecuteScalar<int>("SELECT MAX(\"Version\") FROM \"VersionInfo\"").Should().Be(172);
            copy.ExecuteScalar<string>("SELECT \"Label\" FROM \"Tags\"").Should().Be("wearables");
        }

        [Test]
        public void should_stop_the_update_when_the_copy_fails()
        {
            var connection = GivenOlderDatabase();
            Directory.CreateDirectory(Path.Combine(TestFolderInfo.GetAppDataPath(), "Backups"));
            System.IO.File.WriteAllText(Path.Combine(TestFolderInfo.GetAppDataPath(), "Backups", "update"), "a file where the folder should be");
            var factory = new DbFactory(Mocker.Resolve<IMigrationController>(), Mocker.Resolve<IConnectionStringFactory>(), Mocker.Resolve<IDiskProvider>(), Mocker.Resolve<IRestoreDatabase>(), Subject(), Mocker.Resolve<IPostgresRestore>());

            FluentActions.Invoking(() => factory.Create()).Should().Throw<ScholarrStartupException>().WithMessage("*nothing was changed*");

            using var db = new NpgsqlConnection(connection);
            db.ExecuteScalar<int>("SELECT MAX(\"Version\") FROM \"VersionInfo\"").Should().Be(172);
        }

        private void Restore()
        {
            Mocker.SetConstant(Mocker.Resolve<IDiskProvider>(Scholarr.Test.Common.AutoMoq.FileSystemType.Actual));
            Mocker.Resolve<PostgresRestore>().Restore(Mocker.Resolve<IConnectionStringFactory>().MainDbConnection.ConnectionString);
        }

        private string GivenBackup(string label, string sql = null, int? version = null)
        {
            var path = TestFolderInfo.GetDatabaseRestore();
            var connection = $"Data Source={path};Pooling=False";
            Mocker.Resolve<MigrationController>().Migrate(connection, new MigrationContext(MigrationType.Main, version), DatabaseType.SQLite);

            using var db = new SQLiteConnection(connection);
            db.Execute($"INSERT INTO \"Tags\" (\"Id\", \"Label\") VALUES (7, '{label}'), (9, 'gone'); DELETE FROM \"Tags\" WHERE \"Id\" = 9; {sql}");

            return path;
        }

        private List<string> Labels()
        {
            using var db = Mocker.Resolve<IMainDatabase>().OpenConnection();
            return db.Query<string>("SELECT \"Label\" FROM \"Tags\" ORDER BY \"Id\"").ToList();
        }

        private void Insert(string label)
        {
            using var db = Mocker.Resolve<IMainDatabase>().OpenConnection();
            db.Execute("INSERT INTO \"Tags\" (\"Label\") VALUES (@label)", new { label });
        }

        [TestCase(null)]
        [TestCase(172)]
        public void should_replace_the_library_with_the_backup(int? version)
        {
            Insert("old");
            var file = GivenBackup("new", version: version);
            System.IO.File.WriteAllText(file + ".failed", "an earlier one");

            Restore();
            Insert("next");

            Labels().Should().Equal("new", "next");
            Directory.GetFiles(Path.GetDirectoryName(file), Path.GetFileName(file) + "*").Should().BeEmpty();

            using var db = Mocker.Resolve<IMainDatabase>().OpenConnection();
            db.ExecuteScalar<int>("SELECT \"Id\" FROM \"Tags\" WHERE \"Label\" = 'next'").Should().Be(10, "9 was used before");
        }

        [Test]
        public void should_give_the_same_library_after_a_backup_and_restore()
        {
            Insert("one");
            Backup();
            var first = System.IO.File.ReadAllBytes(File);
            System.IO.File.Move(File, TestFolderInfo.GetDatabaseRestore());
            Insert("two");

            Restore();
            Labels().Should().Equal("one");

            Backup();
            System.IO.File.ReadAllBytes(File).Should().Equal(first);
        }

        [Test]
        public void should_keep_the_old_library_when_the_restore_fails()
        {
            Insert("old");
            var file = GivenBackup("new");

            using (var db = Mocker.Resolve<IMainDatabase>().OpenConnection())
            {
                db.Execute("ALTER TABLE \"Works\" ADD COLUMN \"Extra\" text");
            }

            Restore();
            Insert("next");

            Labels().Should().Equal("old", "next");
            System.IO.File.Exists(file).Should().BeFalse();
            System.IO.File.Exists(file + "-journal").Should().BeFalse();
            System.IO.File.Exists(file + ".failed").Should().BeTrue();
            Scholarr.Test.Common.ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_leave_out_links_to_works_that_are_gone()
        {
            GivenBackup("new", "INSERT INTO \"CollectionWorkLink\" (\"CollectionId\", \"WorkId\", \"IsPrimary\") VALUES (55, 66, 1)");

            Restore();

            Labels().Should().Equal("new");
        }

        private BackupBeforeMigration Subject()
        {
            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.TempFolder).Returns(Path.Combine(TestFolderInfo.GetAppDataPath(), "temp"));
            Mocker.SetConstant(Mocker.Resolve<IDiskProvider>(Scholarr.Test.Common.AutoMoq.FileSystemType.Actual));
            Mocker.SetConstant<IMakeDatabaseBackup>(Mocker.Resolve<MakeDatabaseBackup>());
            Mocker.SetConstant<Common.IArchiveService>(Mocker.Resolve<Common.ArchiveService>());

            return Mocker.Resolve<BackupBeforeMigration>();
        }

        private string GivenOlderDatabase()
        {
            var connection = Mocker.Resolve<IConnectionStringFactory>().MainDbConnection.ConnectionString;

            using (var db = new NpgsqlConnection(connection))
            {
                db.Execute("DROP SCHEMA public CASCADE; CREATE SCHEMA public");
            }

            Mocker.Resolve<MigrationController>().Migrate(connection, new MigrationContext(MigrationType.Main, 172), DatabaseType.PostgreSQL);

            using (var db = new NpgsqlConnection(connection))
            {
                db.Execute("INSERT INTO \"Tags\" (\"Label\") VALUES ('wearables')");
            }

            return connection;
        }
    }
}
