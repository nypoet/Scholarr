using System.Collections.Generic;
using System.IO;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Crossref;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Crossref
{
    // Uses the real Crossref responses in Files/Metadata/crossref; makes no network calls
    [TestFixture]
    public class CrossrefProxyFixture : CoreTest<CrossrefProxy>
    {
        private List<HttpRequest> _requests;

        [SetUp]
        public void Setup()
        {
            _requests = new List<HttpRequest>();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.MetadataContactEmail).Returns("scholarr@example.org");
        }

        private void GivenResponse(string fixture, HttpStatusCode status = HttpStatusCode.OK)
        {
            var content = fixture == null
                ? "{}"
                : File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "crossref", fixture));

            Mocker.GetMock<IProviderHttpClient>()
                .Setup(c => c.Execute(CrossrefProxy.Limits, It.IsAny<HttpRequest>()))
                .Callback<ProviderLimits, HttpRequest>((_, r) => _requests.Add(r))
                .Returns<ProviderLimits, HttpRequest>((_, r) =>
                {
                    if (status != HttpStatusCode.OK)
                    {
                        throw new HttpException(r, new HttpResponse(r, new HttpHeader(), string.Empty, status));
                    }

                    return new HttpResponse(r, new HttpHeader(), content);
                });
        }

        [TestCase("10.1109/TIT.2005.862083")]
        [TestCase("https://doi.org/10.1109/tit.2005.862083")]
        [TestCase("doi:10.1109/TIT.2005.862083")]
        public void should_get_work_by_doi_with_mailto(string doi)
        {
            GivenResponse("work-tao-1.json");

            var work = Subject.GetWork(doi);

            work.Doi.Should().Be("10.1109/tit.2005.862083");
            work.Title.Should().ContainSingle().Which.Should().StartWith("Robust uncertainty principles");
            work.Issued.DateParts[0].Should().Equal(2006, 2);
            work.ContainerTitle.Should().NotBeEmpty();
            work.IsReferencedByCount.Should().BeGreaterThan(0);

            var url = _requests.Should().ContainSingle().Subject.Url.FullUri;
            url.Should().StartWith("https://api.crossref.org/works/10.1109%2Ftit.2005.862083");
            url.Should().Contain("mailto=scholarr%40example.org");
            _requests[0].Headers.Get("User-Agent").Should().Contain("mailto:scholarr@example.org");
        }

        [Test]
        public void unknown_doi_should_return_null()
        {
            GivenResponse(null, HttpStatusCode.NotFound);

            Subject.GetWork("10.9999/none").Should().BeNull();
        }

        [Test]
        public void should_not_call_crossref_without_a_contact_email()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.MetadataContactEmail).Returns(string.Empty);

            Assert.Throws<MetadataProviderException>(() => Subject.GetWork("10.1109/tit.2005.862083"));

            Mocker.GetMock<IProviderHttpClient>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_stay_under_ten_requests_a_second()
        {
            CrossrefProxy.Limits.MinInterval.TotalMilliseconds.Should().BeGreaterThan(100);
            CrossrefProxy.Limits.MaxConcurrent.Should().BeInRange(1, 3);
        }
    }
}
