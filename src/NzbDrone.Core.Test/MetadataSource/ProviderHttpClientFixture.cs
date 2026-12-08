using System;
using System.Collections.Generic;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Common.TPL;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class ProviderHttpClientFixture : CoreTest<ProviderHttpClient>
    {
        private readonly ProviderLimits _limits = new ("TestProvider", TimeSpan.FromMilliseconds(250));
        private HttpRequest _request;
        private List<TimeSpan> _slept;

        [SetUp]
        public void Setup()
        {
            ProviderHttpClient.ResetPauses();
            _request = new HttpRequest("https://provider.example.org/things");
            _slept = new List<TimeSpan>();
            Subject.Sleep = t => _slept.Add(t);
        }

        private HttpResponse Response(HttpStatusCode status, string retryAfter = null)
        {
            var headers = new HttpHeader();

            if (retryAfter != null)
            {
                headers["Retry-After"] = retryAfter;
            }

            return new HttpResponse(_request, headers, "{}", status);
        }

        private Exception Error(HttpStatusCode status, string retryAfter = null)
        {
            var response = Response(status, retryAfter);

            return status == HttpStatusCode.TooManyRequests
                ? new TooManyRequestsException(_request, response)
                : new HttpException(_request, response);
        }

        [Test]
        public void should_return_response_and_keep_to_the_rate_limit()
        {
            Mocker.GetMock<IHttpClient>().Setup(c => c.Execute(_request)).Returns(Response(HttpStatusCode.OK));

            Subject.Execute(_limits, _request).StatusCode.Should().Be(HttpStatusCode.OK);

            Mocker.GetMock<IRateLimitService>().Verify(r => r.WaitAndPulse("TestProvider", TimeSpan.FromMilliseconds(250)), Times.Once());
            _slept.Should().BeEmpty();
        }

        [Test]
        public void should_wait_as_long_as_retry_after_says_then_retry()
        {
            Mocker.GetMock<IHttpClient>().SetupSequence(c => c.Execute(_request))
                .Throws(Error(HttpStatusCode.TooManyRequests, "7"))
                .Returns(Response(HttpStatusCode.OK));

            Subject.Execute(_limits, _request).StatusCode.Should().Be(HttpStatusCode.OK);

            _slept.Should().Equal(TimeSpan.FromSeconds(7));
        }

        [Test]
        public void should_back_off_with_jitter_on_503_without_retry_after()
        {
            Mocker.GetMock<IHttpClient>().SetupSequence(c => c.Execute(_request))
                .Throws(Error(HttpStatusCode.ServiceUnavailable))
                .Throws(Error(HttpStatusCode.ServiceUnavailable))
                .Returns(Response(HttpStatusCode.OK));

            Subject.Execute(_limits, _request);

            _slept.Should().HaveCount(2);
            _slept[0].TotalSeconds.Should().BeInRange(2, 3);
            _slept[1].TotalSeconds.Should().BeInRange(4, 5);
        }

        [Test]
        public void should_give_up_after_max_attempts()
        {
            Mocker.GetMock<IHttpClient>().Setup(c => c.Execute(_request)).Throws(Error(HttpStatusCode.ServiceUnavailable));

            Assert.Throws<MetadataProviderException>(() => Subject.Execute(_limits, _request));

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(_request), Times.Exactly(_limits.MaxAttempts));
        }

        [Test]
        public void should_pause_provider_when_asked_to_wait_longer_than_max_retry_wait()
        {
            // Such as a daily budget that resets in hours
            Mocker.GetMock<IHttpClient>().Setup(c => c.Execute(_request)).Throws(Error(HttpStatusCode.TooManyRequests, "3600"));

            Assert.Throws<MetadataProviderException>(() => Subject.Execute(_limits, _request));
            Assert.Throws<MetadataProviderException>(() => Subject.Execute(_limits, _request));

            // The second call fails fast without contacting the provider, and nothing slept
            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(_request), Times.Once());
            _slept.Should().BeEmpty();
        }

        [Test]
        public void should_not_retry_other_errors()
        {
            Mocker.GetMock<IHttpClient>().Setup(c => c.Execute(_request)).Throws(Error(HttpStatusCode.BadRequest));

            Assert.Throws<HttpException>(() => Subject.Execute(_limits, _request));

            Mocker.GetMock<IHttpClient>().Verify(c => c.Execute(_request), Times.Once());
        }
    }
}
