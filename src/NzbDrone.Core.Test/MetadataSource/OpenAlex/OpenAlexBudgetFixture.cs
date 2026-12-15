using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.OpenAlex
{
    [TestFixture]
    public class OpenAlexBudgetFixture : CoreTest<OpenAlexBudget>
    {
        private Dictionary<string, string> _stored;
        private decimal _cap;

        [SetUp]
        public void Setup()
        {
            OpenAlexBudget.Reset();
            _stored = new Dictionary<string, string>();
            _cap = 0;

            Mocker.GetMock<IConfigRepository>()
                .Setup(r => r.Get(It.IsAny<string>()))
                .Returns<string>(k => _stored.TryGetValue(k, out var v) ? new Config { Key = k, Value = v } : null);
            Mocker.GetMock<IConfigRepository>()
                .Setup(r => r.Upsert(It.IsAny<string>(), It.IsAny<string>()))
                .Callback<string, string>((k, v) => _stored[k] = v);
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexPrepaidCapUsd).Returns(() => _cap);
        }

        [TearDown]
        public void TearDown()
        {
            OpenAlexBudget.Reset();
        }

        // As sent by OpenAlex on 2026-12-08, plus the prepaid header (2026-12-15)
        private static HttpHeader Headers(string remaining = "9804", string usd = "0.9804", string prepaid = null, string reset = "32639")
        {
            var headers = new HttpHeader
            {
                { "x-ratelimit-limit", "10000" },
                { "x-ratelimit-remaining", remaining },
                { "X-RateLimit-Limit-USD", "1" },
                { "x-ratelimit-remaining-usd", usd },
                { "x-ratelimit-reset", reset },
                { "x-ratelimit-cost-usd", "0.0001" }
            };

            if (prepaid != null)
            {
                headers.Add("x-ratelimit-prepaid-remaining-usd", prepaid);
            }

            return headers;
        }

        [Test]
        public void should_read_the_budget_from_response_headers()
        {
            Subject.Update(Headers(prepaid: "5"));

            var budget = Subject.Current;
            budget.Limit.Should().Be(10000);
            budget.Remaining.Should().Be(9804);
            budget.LimitUsd.Should().Be(1m);
            budget.RemainingUsd.Should().Be(0.9804m);
            budget.PrepaidRemainingUsd.Should().Be(5m);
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

        [Test]
        public void prepaid_spending_should_count_but_purchases_should_not()
        {
            Subject.Update(Headers(prepaid: "5"));
            Subject.Update(Headers(prepaid: "4.9"));
            Subject.Update(Headers(prepaid: "10"));
            Subject.Update(Headers(prepaid: "9.8"));

            Subject.Current.PrepaidSpentTodayUsd.Should().Be(0.3m);
        }

        [Test]
        public void prepaid_spending_should_start_again_each_day()
        {
            Subject.Update(Headers(prepaid: "5", reset: "3600"));
            Subject.Update(Headers(prepaid: "4.9", reset: "3590"));
            Subject.Update(Headers(prepaid: "4.9", reset: "90000"));

            Subject.Current.PrepaidSpentTodayUsd.Should().Be(0m);
        }

        [Test]
        public void prepaid_spending_should_survive_a_restart()
        {
            Subject.Update(Headers(prepaid: "5"));
            Subject.Update(Headers(prepaid: "4.5"));
            Subject.RecordCachedPdf();

            OpenAlexBudget.Reset();
            Subject.Update(Headers(prepaid: "4.5", reset: "32600"));

            Subject.Current.PrepaidSpentTodayUsd.Should().Be(0.5m);
            Subject.Current.CachedPdfsToday.Should().Be(1);
        }

        [TestCase("0.26", false)]
        [TestCase("0.25", true)]
        public void with_no_cap_cached_pdfs_should_keep_a_quarter_of_the_free_budget(string free, bool stopped)
        {
            Subject.Update(Headers(usd: free, prepaid: "5"));

            Subject.CachedPdfsStopped.Should().Be(stopped);
        }

        [Test]
        public void with_a_cap_cached_pdfs_should_use_prepaid_credit_up_to_it()
        {
            _cap = 0.5m;
            Subject.Update(Headers(usd: "0.1", prepaid: "5"));
            Subject.CachedPdfsStopped.Should().BeFalse();

            Subject.Update(Headers(usd: "0", prepaid: "4.65"));
            Subject.CachedPdfsStopped.Should().BeTrue();
        }

        [Test]
        public void metadata_should_pause_only_when_the_free_budget_and_the_cap_are_used_up()
        {
            Subject.Update(Headers(usd: "0.005", prepaid: "5"));
            Subject.MetadataPaused.Should().BeTrue();

            _cap = 0.1m;
            Subject.MetadataPaused.Should().BeFalse();

            Subject.Update(Headers(usd: "0", prepaid: "4.9"));
            Subject.MetadataPaused.Should().BeTrue();
        }

        [Test]
        public void nothing_should_stay_paused_past_the_reset()
        {
            Subject.Update(Headers(usd: "0", prepaid: "0", reset: "0"));

            Subject.MetadataPaused.Should().BeFalse();
            Subject.CachedPdfsStopped.Should().BeFalse();
        }

        [Test]
        public void a_cached_pdf_should_be_paid_from_the_free_budget_then_prepaid_credit()
        {
            _cap = 1;
            Subject.Update(Headers(usd: "0.015", prepaid: "5"));

            Subject.RecordCachedPdf();
            Subject.Current.RemainingUsd.Should().Be(0.005m);
            Subject.Current.PrepaidSpentTodayUsd.Should().Be(0m);

            Subject.RecordCachedPdf();
            Subject.Current.PrepaidSpentTodayUsd.Should().Be(0.01m);
            Subject.Current.CachedPdfsToday.Should().Be(2);

            // OpenAlex's next report shows the same PDF gone; it isn't counted twice
            Subject.Update(Headers(usd: "0.005", prepaid: "4.99"));
            Subject.Current.PrepaidSpentTodayUsd.Should().Be(0.01m);
        }

        [Test]
        public void should_tell_the_health_check_when_cached_pdfs_stop()
        {
            Subject.Update(Headers(usd: "0.9"));
            Subject.Update(Headers(usd: "0.8"));
            Mocker.GetMock<IEventAggregator>().Verify(e => e.PublishEvent(It.IsAny<OpenAlexBudgetChangedEvent>()), Times.Never());

            Subject.Update(Headers(usd: "0.2"));
            Mocker.GetMock<IEventAggregator>().Verify(e => e.PublishEvent(It.IsAny<OpenAlexBudgetChangedEvent>()), Times.Once());
        }
    }
}
