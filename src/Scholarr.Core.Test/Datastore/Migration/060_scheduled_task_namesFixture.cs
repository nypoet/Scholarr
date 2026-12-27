using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Backup;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class scheduled_task_namesFixture : MigrationTest<scheduled_task_names>
    {
        [Test]
        public void scheduled_tasks_should_keep_their_last_run()
        {
            var lastRun = new DateTime(2026, 12, 20, 3, 0, 0, DateTimeKind.Utc);

            var db = WithMigrationTestDb(c => c.Insert.IntoTable("ScheduledTasks").Row(new
            {
                TypeName = "NzbDrone.Core.Backup.BackupCommand",
                Interval = 10080,
                LastExecution = lastRun
            }));

            var task = db.Query<ScheduledTask060>("SELECT \"TypeName\", \"LastExecution\" FROM \"ScheduledTasks\"").Single();

            task.TypeName.Should().Be(typeof(BackupCommand).FullName);
            task.LastExecution.Should().Be(lastRun);
        }

        private class ScheduledTask060
        {
            public string TypeName { get; set; }
            public DateTime LastExecution { get; set; }
        }
    }
}
