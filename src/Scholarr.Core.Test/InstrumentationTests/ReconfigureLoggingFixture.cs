using System.Linq;
using FluentAssertions;
using NLog;
using NLog.Targets.Syslog;
using NUnit.Framework;
using Scholarr.Core.Configuration;
using Scholarr.Core.Instrumentation;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.InstrumentationTests
{
    [TestFixture]
    [NonParallelizable]
    public class ReconfigureLoggingFixture : CoreTest<ReconfigureLogging>
    {
        [TearDown]
        public void RemoveSyslog()
        {
            foreach (var rule in LogManager.Configuration.LoggingRules.Where(r => r.Targets.Any(t => t is SyslogTarget)).ToList())
            {
                LogManager.Configuration.LoggingRules.Remove(rule);
            }

            LogManager.Configuration.RemoveTarget("syslogTarget");
            LogManager.ReconfigExistingLoggers();
        }

        [Test]
        public void should_remove_secrets_from_syslog_lines()
        {
            var config = Mocker.GetMock<IConfigFileProvider>();
            config.SetupGet(c => c.LogLevel).Returns("info");
            config.SetupGet(c => c.SyslogServer).Returns("127.0.0.1");
            config.SetupGet(c => c.SyslogPort).Returns(9);
            config.SetupGet(c => c.SyslogLevel).Returns("fatal");
            config.SetupGet(c => c.InstanceName).Returns("Scholarr");

            Subject.Reconfigure();

            var target = LogManager.Configuration.FindTargetByName<SyslogTarget>("syslogTarget");
            var line = target.Layout.Render(LogEventInfo.Create(LogLevel.Info, "test", "Requesting https://api.example.org/works?apikey=5e6f7a8b9c&page=2"));

            line.Should().Contain("|INFO|test|Requesting").And.Contain("page=2").And.NotContain("5e6f7a8b9c");
        }
    }
}
