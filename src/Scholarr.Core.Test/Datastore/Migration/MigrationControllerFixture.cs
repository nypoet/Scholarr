using System;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NLog;
using NLog.Config;
using NLog.Targets;
using NUnit.Framework;
using Scholarr.Core.Datastore;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class MigrationControllerFixture
    {
        [Test]
        public void should_not_log_the_database_login()
        {
            using var target = new MemoryTarget { Layout = "${message}" };
            var config = new LoggingConfiguration();
            config.AddRuleForAllLevels(target);
            using var factory = new LogFactory { Configuration = config };

            var controller = new MigrationController(factory.GetLogger("test"), NullLoggerProvider.Instance);

            // Nothing listens on port 1; the line is written before it connects
            Action migrate = () => controller.Migrate("Database=library;Host=127.0.0.1;Username=reader;Password=\"top;secret\";Port=1", new MigrationContext(MigrationType.Main), DatabaseType.PostgreSQL);

            migrate.Should().Throw<Exception>();
            target.Logs.Should().ContainSingle(l => l.Contains("library")).Which.Should().NotContainAny("reader", "top", "secret");
        }
    }
}
