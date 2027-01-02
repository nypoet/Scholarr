using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.Cache;
using Scholarr.Common.Messaging;
using Scholarr.Core.HealthCheck;
using Scholarr.Core.Lifecycle;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.HealthCheck
{
    [TestFixture]
    public class HealthCheckOrderFixture : CoreTest<HealthCheckService>
    {
        private class ChangedEvent : IEvent
        {
        }

        [CheckOn(typeof(ChangedEvent))]
        private class FirstCheck : IProvideHealthCheck
        {
            public bool IsWrong { get; set; }
            public bool CheckOnStartup => true;
            public bool CheckOnSchedule => true;

            public Core.HealthCheck.HealthCheck Check()
            {
                return IsWrong ? new Core.HealthCheck.HealthCheck(GetType(), HealthCheckResult.Warning, "Wrong", "#wrong") : new Core.HealthCheck.HealthCheck(GetType());
            }
        }

        private class SecondCheck : IProvideHealthCheck
        {
            public Action OnCheck { get; set; }
            public bool CheckOnStartup => true;
            public bool CheckOnSchedule => true;

            public Core.HealthCheck.HealthCheck Check()
            {
                OnCheck();
                return new Core.HealthCheck.HealthCheck(GetType());
            }
        }

        // The release check gets an answer that shows the clock is wrong, just after the clock was checked (#164)
        [Test]
        public void should_keep_a_newer_result_from_during_the_run()
        {
            var first = new FirstCheck();
            var second = new SecondCheck();
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());
            Mocker.SetConstant<IEnumerable<IProvideHealthCheck>>(new IProvideHealthCheck[] { first, second });

            second.OnCheck = () =>
            {
                first.IsWrong = true;
                Subject.HandleAsync(new ChangedEvent());
            };

            Subject.HandleAsync(new ApplicationStartedEvent());

            Subject.Results().Select(r => r.Message).Should().Equal("Wrong");
        }
    }
}
