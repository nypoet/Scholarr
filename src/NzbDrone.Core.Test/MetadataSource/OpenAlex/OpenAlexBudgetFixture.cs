using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.OpenAlex
{
    [TestFixture]
    public class OpenAlexBudgetFixture : CoreTest<OpenAlexBudget>
    {
        [SetUp]
        public void Setup()
        {
            OpenAlexBudget.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            OpenAlexBudget.Reset();
        }

        // As sent by OpenAlex on 2026-12-08
        private static HttpHeader Headers(string remaining = "9804") => new ()
        {
            { "x-ratelimit-limit", "10000" },
            { "x-ratelimit-remaining", remaining },
            { "X-RateLimit-Limit-USD", "1" },
            { "x-ratelimit-remaining-usd", "0.9804" },
            { "x-ratelimit-reset", "32639" },
            { "x-ratelimit-cost-usd", "0.0001" }
        };

        [Test]
        public void should_read_the_budget_from_response_headers()
        {
            Subject.Update(Headers());

            var budget = Subject.Current;
            budget.Limit.Should().Be(10000);
            budget.Remaining.Should().Be(9804);
            budget.LimitUsd.Should().Be(1m);
            budget.RemainingUsd.Should().Be(0.9804m);
            budget.ResetsAt.Should().BeCloseTo(DateTime.UtcNow.AddSeconds(32639), TimeSpan.FromSeconds(5));
            budget.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        }

        [Test]
        public void should_keep_the_last_budget_when_headers_are_missing_or_invalid()
        {
            Subject.Current.Remaining.Should().BeNull();

            Subject.Update(Headers());
            Subject.Update(new HttpHeader());
            Subject.Update(Headers("lots"));
            Subject.Update(null);

            Subject.Current.Remaining.Should().Be(9804);
        }
    }
}
