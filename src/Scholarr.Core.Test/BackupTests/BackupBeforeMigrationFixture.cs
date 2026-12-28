using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Exceptions;
using Scholarr.Common.Extensions;
using Scholarr.Core.Backup;
using Scholarr.Core.Datastore;
using Scholarr.Core.Datastore.Migration.Framework;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;
using Scholarr.Test.Common.AutoMoq;

namespace Scholarr.Core.Test.BackupTests
{
    [TestFixture]
    public class BackupBeforeMigrationFixture : CoreTest<BackupBeforeMigration>
    {
        private string _connection;
        private string _folder;

        [SetUp]
        public void Setup()
        {
            WithTempAsAppPath();
            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.TempFolder).Returns(Path.Combine(TestFolderInfo.GetAppDataPath(), "temp"));
            Mocker.SetConstant(Mocker.Resolve<IDiskProvider>(FileSystemType.Actual));
            Mocker.SetConstant<IMakeDatabaseBackup>(Mocker.Resolve<MakeDatabaseBackup>());
            Mocker.SetConstant<IArchiveService>(Mocker.Resolve<ArchiveService>());

            _connection = new SQLiteConnectionStringBuilder { DataSource = TestFolderInfo.GetDatabase(), JournalMode = SQLiteJournalModeEnum.Wal }.ConnectionString;
            _folder = Path.Combine(TestFolderInfo.GetAppDataPath(), "Backups", "update");
            File.WriteAllText(TestFolderInfo.GetConfigPath(), "<Config />");
        }

        private void GivenDatabase(int version)
        {
            Mocker.Resolve<MigrationController>().Migrate(_connection, new MigrationContext(MigrationType.Main, version), DatabaseType.SQLite);
        }

        private void Run(string sql)
        {
            using var db = new SQLiteConnection(_connection);
            db.Execute(sql);
        }

        private List<string> Copies(string folder = null)
        {
            folder ??= _folder;

            return Directory.Exists(folder) ? Directory.GetFiles(folder).ToList() : new List<string>();
        }

        [Test]
        public void should_save_the_library_and_settings_before_an_update()
        {
            GivenDatabase(172);
            Run("INSERT INTO \"Tags\" (\"Label\") VALUES ('wearables')");

            Subject.Backup(_connection, DatabaseType.SQLite);

            var copy = Copies().Should().ContainSingle().Subject;
            BackupService.BackupFileRegex.IsMatch(copy).Should().BeTrue();

            var extracted = Path.Combine(TestFolderInfo.GetAppDataPath(), "extracted");
            Mocker.Resolve<ArchiveService>().Extract(copy, extracted);
            File.Exists(Path.Combine(extracted, "config.xml")).Should().BeTrue();

            using var db = new SQLiteConnection($"Data Source={Path.Combine(extracted, "scholarr.db")}");
            db.ExecuteScalar<string>("SELECT \"Label\" FROM \"Tags\"").Should().Be("wearables");
            db.ExecuteScalar<int>("SELECT MAX(\"Version\") FROM \"VersionInfo\"").Should().Be(172);
        }

        [Test]
        public void should_save_nothing_when_the_database_is_up_to_date()
        {
            Mocker.Resolve<MigrationController>().Migrate(_connection, new MigrationContext(MigrationType.Main), DatabaseType.SQLite);

            Subject.Backup(_connection, DatabaseType.SQLite);

            Copies().Should().BeEmpty();
        }

        [Test]
        public void should_save_nothing_for_a_new_install()
        {
            Subject.Backup(_connection, DatabaseType.SQLite);

            Copies().Should().BeEmpty();
            File.Exists(TestFolderInfo.GetDatabase()).Should().BeFalse();
        }

        [Test]
        public void should_not_save_the_same_database_again()
        {
            GivenDatabase(172);

            Subject.Backup(_connection, DatabaseType.SQLite);
            File.Move(Copies().Single(), Path.Combine(_folder, "scholarr_backup_2026.01.01_00.00.00.zip"));
            Subject.Backup(_connection, DatabaseType.SQLite);
            Copies().Should().ContainSingle();

            Run("INSERT INTO \"Tags\" (\"Label\") VALUES ('wearables')");
            Subject.Backup(_connection, DatabaseType.SQLite);
            Copies().Should().HaveCount(2);
        }

        [Test]
        public void should_keep_a_copy_when_two_are_made_in_the_same_second()
        {
            GivenDatabase(172);

            for (var i = 0; i < 5; i++)
            {
                Subject.Backup(_connection, DatabaseType.SQLite);
                Copies().Should().ContainSingle();
            }
        }

        [Test]
        public void should_use_the_backup_settings()
        {
            var folder = Path.Combine(TestFolderInfo.GetAppDataPath(), "elsewhere");
            GivenDatabase(172);
            Run($"INSERT INTO \"Config\" (\"Key\", \"Value\") VALUES ('backupfolder', '{folder}'), ('backupretention', '7')");

            Directory.CreateDirectory(Path.Combine(folder, "update"));
            foreach (var (name, days) in new[] { ("scholarr_backup_1.zip", 8), ("scholarr_backup_2.zip", 6), ("notes.txt", 100) })
            {
                var file = Path.Combine(folder, "update", name);
                File.WriteAllText(file, "old");
                File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-days));
            }

            Subject.Backup(_connection, DatabaseType.SQLite);

            var left = Copies(Path.Combine(folder, "update")).Select(Path.GetFileName).ToList();
            left.Should().HaveCount(3).And.Contain("scholarr_backup_2.zip").And.Contain("notes.txt").And.NotContain("scholarr_backup_1.zip");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_stop_the_update_when_the_copy_fails()
        {
            GivenDatabase(172);
            Directory.CreateDirectory(Path.GetDirectoryName(_folder));
            File.WriteAllText(_folder, "a file where the folder should be");

            Start().Should().Throw<ScholarrStartupException>().WithMessage("*nothing was changed*");
            using var db = new SQLiteConnection(_connection);
            db.ExecuteScalar<int>("SELECT MAX(\"Version\") FROM \"VersionInfo\"").Should().Be(172);
        }

        [Test]
        public void a_failed_update_should_say_so_and_not_call_the_database_corrupt()
        {
            GivenDatabase(172);
            Run("ALTER TABLE \"CustomFilters\" RENAME TO \"Missing\"");

            Start().Should().Throw<ScholarrStartupException>().WithMessage("*couldn't be opened or updated*").Which.Should().NotBeOfType<CorruptDatabaseException>();
        }

        [Test]
        public void a_damaged_database_should_be_called_corrupt()
        {
            File.WriteAllText(TestFolderInfo.GetDatabase(), string.Concat(Enumerable.Repeat("this is not a database ", 100)));

            Start().Should().Throw<CorruptDatabaseException>();
        }

        private Action Start()
        {
            Mocker.SetConstant<IBackupBeforeMigration>(Subject);
            Mocker.SetConstant<IMigrationController>(Mocker.Resolve<MigrationController>());
            Mocker.GetMock<IConnectionStringFactory>().SetupGet(c => c.MainDbConnection).Returns(new DatabaseConnectionInfo(DatabaseType.SQLite, _connection));

            return () => Mocker.Resolve<DbFactory>().Create();
        }
    }
}
