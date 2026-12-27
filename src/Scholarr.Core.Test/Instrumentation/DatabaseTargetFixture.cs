using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using FluentAssertions;
using NLog;
using NUnit.Framework;
using Scholarr.Common.Instrumentation;
using Scholarr.Core.Datastore.Migration.Framework;
using Scholarr.Core.Instrumentation;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.Instrumentation
{
    [TestFixture]
    public class DatabaseTargetFixture : DbTest<DatabaseTarget, Log>
    {
        // The log is written in the background, which can take a while on a slow disk (#98)
        private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(15);

        private static string _uniqueMessage;
        private Logger _logger;

        protected override MigrationType MigrationType => MigrationType.Log;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<ILogRepository, LogRepository>();
            Mocker.Resolve<DatabaseTarget>().Register();

            LogManager.ReconfigExistingLoggers();

            _logger = ScholarrLogger.GetLogger(this);

            _uniqueMessage = "Unique message: " + Guid.NewGuid();
        }

        [Test]
        public void write_log()
        {
            _logger.Info(_uniqueMessage);

            var stored = WaitForLog();

            stored.Message.Should().Be(_uniqueMessage);
            VerifyLog(stored, LogLevel.Info);
        }

        [Test]
        public void write_long_log()
        {
            var message = string.Empty;
            for (var i = 0; i < 100; i++)
            {
                message += Guid.NewGuid();
            }

            _logger.Info(message);

            var stored = WaitForLog();

            stored.Message.Should().HaveLength(message.Length);
            stored.Message.Should().Be(message);
            VerifyLog(stored, LogLevel.Info);
        }

        [Test]
        public void write_log_exception()
        {
            var ex = new InvalidOperationException("Fake Exception");

            _logger.Error(ex, _uniqueMessage);

            var stored = WaitForLog();

            VerifyLog(stored, LogLevel.Error);
            stored.Message.Should().Be(_uniqueMessage + ": " + ex.Message);
            stored.ExceptionType.Should().Be(ex.GetType().ToString());
            stored.Exception.Should().Be(ex.ToString());

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void exception_log_with_no_message_should_use_exceptions_message()
        {
            var ex = new InvalidOperationException("Fake Exception");
            _uniqueMessage = string.Empty;

            _logger.Error(ex, _uniqueMessage);

            var stored = WaitForLog();

            stored.Message.Should().Be(ex.Message);

            VerifyLog(stored, LogLevel.Error);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void null_string_as_arg_should_not_fail()
        {
            var epFile = new BookFile();
            _logger.Debug("File {0} no longer exists on disk. removing from database.", epFile.Path);

            Thread.Sleep(1000);

            epFile.Path.Should().BeNull();
        }

        [TearDown]
        public void Teardown()
        {
            Mocker.Resolve<DatabaseTarget>().UnRegister();
        }

        private Log WaitForLog()
        {
            var waited = Stopwatch.StartNew();

            while (!AllStoredModels.Any() && waited.Elapsed < MaxWait)
            {
                Thread.Sleep(50);
            }

            return StoredModel;
        }

        private void VerifyLog(Log logItem, LogLevel level)
        {
            logItem.Time.Should().BeWithin(MaxWait);
            logItem.Logger.Should().Be(GetType().Name);
            logItem.Level.Should().Be(level.Name);
            _logger.Name.Should().EndWith(logItem.Logger);
        }
    }
}
