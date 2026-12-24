using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Framework
{
    // #82: the first test in a fresh test process must see its warnings too; run this one alone to check
    [TestFixture]
    public class LoggingTestFixture : CoreTest
    {
        [Test]
        public void a_test_run_alone_should_record_its_warnings()
        {
            TestLogger.Warn("A warning the test expects");

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void the_test_logger_should_be_named_for_tests()
        {
            TestLogger.Name.Should().Be("TestLogger");
        }
    }
}
