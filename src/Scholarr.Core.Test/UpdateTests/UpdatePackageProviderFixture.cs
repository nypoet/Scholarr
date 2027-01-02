using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http;
using Scholarr.Core.Configuration;
using Scholarr.Core.Test.Framework;
using Scholarr.Core.Update;

namespace Scholarr.Core.Test.UpdateTests
{
    [TestFixture]
    public class UpdatePackageProviderFixture : CoreTest<UpdatePackageProvider>
    {
        private const string Releases = @"[
            { ""tag_name"": ""v0.1.0"", ""draft"": false, ""prerelease"": false, ""created_at"": ""2027-02-01T10:00:00Z"", ""published_at"": ""2027-02-01T12:00:00Z"", ""body"": ""First one"" },
            { ""tag_name"": ""v0.2.0"", ""draft"": false, ""prerelease"": false, ""created_at"": ""2027-03-01T10:00:00Z"", ""published_at"": ""2027-03-01T12:00:00Z"", ""body"": ""## New\r\n- A button (#12)\r\n* Another\r\n\r\n## Bug fixes\r\n- A crash\r\n"" },
            { ""tag_name"": ""v0.3.0"", ""draft"": false, ""prerelease"": true, ""created_at"": ""2027-04-01T10:00:00Z"", ""published_at"": ""2027-04-01T12:00:00Z"" },
            { ""tag_name"": ""v0.4.0"", ""draft"": true, ""prerelease"": false, ""created_at"": ""2027-05-01T10:00:00Z"", ""published_at"": null },
            { ""tag_name"": ""nightly"", ""draft"": false, ""prerelease"": false, ""created_at"": ""2027-05-01T10:00:00Z"", ""published_at"": ""2027-05-01T12:00:00Z"" }
        ]";

        private HttpRequest _request;

        private void GivenAnswer(string content, HttpStatusCode code = HttpStatusCode.OK)
        {
            Mocker.GetMock<IHttpClient>().Setup(c => c.Get(It.IsAny<HttpRequest>())).Returns<HttpRequest>(r =>
            {
                _request = r;
                return new HttpResponse(r, new HttpHeader(), content, code);
            });
        }

        private void VerifyAsked(int times)
        {
            Mocker.GetMock<IHttpClient>().Verify(c => c.Get(It.IsAny<HttpRequest>()), Times.Exactly(times));
        }

        [Test]
        public void should_list_releases_with_the_newest_first()
        {
            GivenAnswer(Releases);

            var releases = Subject.GetReleases();

            releases.Select(r => r.Version).Should().Equal(new Version(0, 2, 0, 0), new Version(0, 1, 0, 0));
            releases[0].Changes.New.Should().Equal("A button (#12)", "Another");
            releases[0].Changes.Fixed.Should().Equal("A crash");
            releases[0].Url.Should().Be("https://github.com/nypoet/Scholarr/releases/tag/v0.2.0");
            releases[0].SourceDate.ToUniversalTime().Should().Be(new DateTime(2027, 3, 1, 10, 0, 0, DateTimeKind.Utc));
            releases[1].Changes.Should().BeNull();

            // Without one it can't be downloaded or installed
            releases.Should().OnlyContain(r => r.FileName == null);
        }

        [Test]
        public void should_send_nothing_but_the_name_and_version()
        {
            GivenAnswer("[]");

            Subject.GetReleases().Should().BeEmpty();

            _request.Url.FullUri.Should().Be("https://api.github.com/repos/nypoet/Scholarr/releases?per_page=20");
            _request.Method.Should().Be(HttpMethod.Get);
            _request.UseSimplifiedUserAgent.Should().BeTrue();
        }

        [Test]
        public void should_ask_once_a_day()
        {
            GivenAnswer("[]");

            Subject.GetReleases();
            Subject.GetReleases();

            VerifyAsked(1);
        }

        [TestCase("rate limit", HttpStatusCode.Forbidden)]
        [TestCase("<html>", HttpStatusCode.OK)]
        public void should_not_keep_asking_when_it_fails(string content, HttpStatusCode code)
        {
            GivenAnswer(content, code);

            Subject.Invoking(s => s.GetReleases()).Should().Throw<Exception>();
            Subject.Invoking(s => s.GetReleases()).Should().Throw<Exception>();

            VerifyAsked(1);
        }

        [Test]
        public void should_not_ask_when_it_is_turned_off()
        {
            Mocker.SetConstant<IUpdatePackageProvider>(Subject);
            Mocker.GetMock<IConfigFileProvider>().Setup(c => c.CheckForUpdates).Returns(false);

            Mocker.Resolve<RecentUpdateProvider>().GetRecentUpdatePackages().Should().BeEmpty();

            Mocker.GetMock<IHttpClient>().VerifyNoOtherCalls();
        }
    }
}
