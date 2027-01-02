using System;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http;
using Scholarr.Core.HealthCheck;
using Scholarr.Core.HealthCheck.Checks;
using Scholarr.Core.Localization;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.HealthCheck
{
    [TestFixture]
    public class ClockReaderFixture : CoreTest
    {
        private static readonly DateTime RealTime = new (2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);

        private DateTime _clock;
        private long _counter;
        private ClockReader _reader;

        [SetUp]
        public void Setup()
        {
            _clock = RealTime;
            _counter = 5000;
            _reader = new ClockReader(Mocker.GetMock<IEventAggregator>().Object, () => _clock, () => _counter);
            Mocker.GetMock<ILocalizationService>().Setup(s => s.GetLocalizedString(It.IsAny<string>())).Returns<string>(k => k + " {0}");
        }

        private void GivenAnswer(string url = "https://api.openalex.org/works", string date = null, string age = null)
        {
            var headers = new HttpHeader { { "Date", date ?? RealTime.ToString("r") } };

            if (age != null)
            {
                headers.Add("Age", age);
            }

            _reader.PostResponse(new HttpResponse(new HttpRequest(url), headers, string.Empty));
        }

        private void VerifyChanges(int times)
        {
            Mocker.GetMock<IEventAggregator>().Verify(e => e.PublishEvent(It.IsAny<ClockChangedEvent>()), Times.Exactly(times));
        }

        [TestCase(9, null)]
        [TestCase(-9, null)]
        [TestCase(25, "ClockAheadHealthCheck 25 minutes")]
        [TestCase(-25, "ClockBehindHealthCheck 25 minutes")]
        [TestCase(60 * 5, "ClockAheadHealthCheck 5 hours")]
        [TestCase(-60 * 24 * 3, "ClockBehindHealthCheck 3 days")]
        public void should_warn_when_the_clock_is_wrong(int minutesAhead, string message)
        {
            _clock = RealTime.AddMinutes(minutesAhead);

            GivenAnswer();

            var check = new ClockCheck(_reader, Mocker.GetMock<ILocalizationService>().Object).Check();

            check.Message.Should().Be(message);
            VerifyChanges(message == null ? 0 : 1);
        }

        [Test]
        public void should_be_quiet_before_the_first_answer()
        {
            _reader.Offset.Should().Be(TimeSpan.Zero);
        }

        [TestCase("https://indexer.example.org/api", null)]
        [TestCase("https://api.openalex.org/works", "yesterday")]
        public void should_ignore_other_servers_and_answers_without_a_time(string url, string date)
        {
            _clock = RealTime.AddHours(3);

            GivenAnswer(url, date);

            _reader.Offset.Should().Be(TimeSpan.Zero);
        }

        [Test]
        public void should_add_the_age_of_an_answer_from_a_cache()
        {
            _clock = RealTime.AddHours(1);

            GivenAnswer(age: "3600");

            _reader.Offset.Should().Be(TimeSpan.Zero);
        }

        [Test]
        public void should_clear_with_a_right_answer()
        {
            _clock = RealTime.AddHours(3);
            GivenAnswer();
            GivenAnswer();
            _clock = RealTime;
            GivenAnswer();

            _reader.Offset.Should().Be(TimeSpan.Zero);
            VerifyChanges(2);
        }

        [Test]
        public void should_notice_that_the_clock_was_set_right()
        {
            _clock = RealTime.AddHours(3);
            GivenAnswer();

            // An hour later, still wrong, and then set right
            _counter += 3600 * 1000;
            _clock = _clock.AddHours(1);
            _reader.Offset.Should().Be(TimeSpan.FromHours(3));

            _clock = RealTime.AddHours(1);
            _reader.Offset.Should().Be(TimeSpan.Zero);
        }

        [Test]
        public void should_not_mistake_sleep_for_a_wrong_clock()
        {
            GivenAnswer();

            // The clock went on while the counter stood still
            _clock = RealTime.AddHours(8);

            _reader.Offset.Should().Be(TimeSpan.Zero);
        }
    }
}
