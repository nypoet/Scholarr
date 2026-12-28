using System.Data.SQLite;
using System.IO;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Core.Backup;
using Scholarr.Core.Datastore;
using Scholarr.Core.Datastore.Migration.Framework;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common.AutoMoq;

namespace Scholarr.Core.Test.BackupTests
{
    [TestFixture]
    public class RestoreBackupFixture : CoreTest<BackupService>
    {
        private string _folder;

        [SetUp]
        public void Setup()
        {
            WithTempAsAppPath();
            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.TempFolder).Returns(Path.Combine(TestFolderInfo.GetAppDataPath(), "temp"));
            Mocker.SetConstant(Mocker.Resolve<IDiskProvider>(FileSystemType.Actual));
            Mocker.SetConstant<IArchiveService>(Mocker.Resolve<ArchiveService>());

            _folder = Path.Combine(TestFolderInfo.GetAppDataPath(), "made");
            Directory.CreateDirectory(_folder);
            File.WriteAllText(TestFolderInfo.GetConfigPath(), "<Config><Port>1</Port><PostgresHost>now</PostgresHost></Config>");
        }

        private string GivenBackup(string sql = null, string config = "<Config><Port>2</Port><PostgresHost>before</PostgresHost><PostgresUser>before</PostgresUser></Config>")
        {
            var library = Path.Combine(_folder, "scholarr.db");
            var connection = $"Data Source={library};Pooling=False";
            Mocker.Resolve<MigrationController>().Migrate(connection, new MigrationContext(MigrationType.Main, 172), DatabaseType.SQLite);

            if (sql != null)
            {
                using var db = new SQLiteConnection(connection);
                db.Execute(sql);
            }

            return Zip(library, config);
        }

        private string Zip(string library, string config)
        {
            var settings = Path.Combine(_folder, "config.xml");
            File.WriteAllText(settings, config);

            var zip = Path.Combine(_folder, "backup.zip");
            Mocker.Resolve<ArchiveService>().CreateZip(zip, new[] { library, settings });

            return zip;
        }

        private void NothingShouldChange(string backup, string message)
        {
            Subject.Invoking(s => s.Restore(backup)).Should().Throw<RestoreBackupFailedException>().WithMessage(message);

            File.Exists(TestFolderInfo.GetDatabaseRestore()).Should().BeFalse();
            File.ReadAllText(TestFolderInfo.GetConfigPath()).Should().Contain("<Port>1</Port>");
        }

        [Test]
        public void should_restore_settings_but_keep_the_connection_to_the_database()
        {
            Subject.Restore(GivenBackup());

            File.Exists(TestFolderInfo.GetDatabaseRestore()).Should().BeTrue();
            File.ReadAllText(TestFolderInfo.GetConfigPath()).Should().Contain("<Port>2</Port>").And.Contain("<PostgresHost>now</PostgresHost>").And.NotContain("before");
        }

        [Test]
        public void should_refuse_a_backup_from_a_newer_version()
        {
            NothingShouldChange(GivenBackup("INSERT INTO \"VersionInfo\" (\"Version\", \"AppliedOn\") VALUES (99999, '2026-01-01')"), "*newer Scholarr*");
        }

        [Test]
        public void should_refuse_a_file_that_is_not_a_library()
        {
            var library = Path.Combine(_folder, "scholarr.db");
            File.WriteAllText(library, string.Concat(Enumerable.Repeat("this is not a database ", 100)));

            NothingShouldChange(Zip(library, "<Config />"), "*not a Scholarr library*");
            NothingShouldChange(library, "*not a Scholarr library*");
        }
    }
}
