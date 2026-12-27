using System;
using System.IO;
using FluentAssertions;
using NLog;
using NLog.Config;
using NUnit.Framework;
using Scholarr.Common.Instrumentation;

namespace Scholarr.Common.Test.InstrumentationTests
{
    [TestFixture]
    [NonParallelizable]
    public class ConsoleLogFixture
    {
        private const string Secret = "5e6f7a8b9c";

        [Test]
        public void should_remove_secrets_from_messages_and_exceptions()
        {
            var written = Write(l =>
            {
                l.Info("Requesting https://api.example.org/works?apikey={0}&page=2", Secret);
                l.Error(new InvalidOperationException("Refused https://api.example.org/works?apikey=" + Secret), "Search failed");
            });

            written.Should().NotContain(Secret).And.Contain("(removed)").And.Contain("page=2").And.Contain("Refused");
        }

        [Test]
        public void should_leave_other_lines_alone()
        {
            Write(l => l.Info("Scholarr is starting")).Should().Be("[Info] test: Scholarr is starting " + Environment.NewLine);
        }

        private static string Write(Action<Logger> log)
        {
            var output = Console.Out;
            using var written = new StringWriter();
            Console.SetOut(written);

            try
            {
                using var target = ScholarrLogger.ConsoleTarget();
                var config = new LoggingConfiguration();
                config.AddRuleForAllLevels(target);
                using var factory = new LogFactory { Configuration = config };

                log(factory.GetLogger("test"));
                factory.Flush();
            }
            finally
            {
                Console.SetOut(output);
            }

            return written.ToString();
        }
    }
}
