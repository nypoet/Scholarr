using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Arxiv;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MetadataSource.Arxiv
{
    // Uses the real arXiv responses in Files/Metadata/arxiv; makes no network calls
    [TestFixture]
    public class ArxivProxyFixture : CoreTest<ArxivProxy>
    {
        // What arXiv sends for an ID it cannot parse
        private const string ErrorFeed = @"<feed xmlns=""http://www.w3.org/2005/Atom""><entry><id>http://arxiv.org/api/errors#incorrect_id_format_for_bad</id><title>Error</title><summary>incorrect id format for bad</summary></entry></feed>";

        private List<HttpRequest> _requests;

        public static string Fixture(string name) =>
            File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "arxiv", name));

        [SetUp]
        public void Setup()
        {
            _requests = new List<HttpRequest>();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.MetadataContactEmail).Returns("scholarr@example.org");
            GivenResponse(Fixture("search-tao.xml"));
        }

        private void GivenResponse(string content)
        {
            Mocker.GetMock<IProviderHttpClient>()
                .Setup(c => c.Execute(ArxivProxy.Limits, It.IsAny<HttpRequest>()))
                .Callback<ProviderLimits, HttpRequest>((_, r) => _requests.Add(r))
                .Returns<ProviderLimits, HttpRequest>((_, r) => new HttpResponse(r, new HttpHeader(), content));
        }

        [TestCase("2610.02945", "2610.02945", 0)]
        [TestCase("http://arxiv.org/abs/2610.02945v2", "2610.02945", 2)]
        [TestCase("https://arxiv.org/pdf/2610.36207v1", "2610.36207", 1)]
        [TestCase("arXiv:1409.0473", "1409.0473", 0)]
        [TestCase("https://arxiv.org/abs/math/0211159v3", "math/0211159", 3)]
        [TestCase("hep-th/9901001", "hep-th/9901001", 0)]
        [TestCase("http://arxiv.org/api/errors#incorrect_id_format_for_bad", null, 0)]
        [TestCase("10.1109/tit.2005.862083", null, 0)]
        [TestCase(null, null, 0)]
        public void should_parse_arxiv_ids(string id, string bare, int version)
        {
            ArxivProxy.ParseId(id).Should().Be((bare, version));
        }

        [Test]
        public void should_get_entries_by_id_with_user_agent()
        {
            var entries = Subject.GetEntries(new[] { "http://arxiv.org/abs/2610.36207v1", "2610.36207", "2610.02945" });

            entries.Should().HaveCount(3);
            var url = _requests.Should().ContainSingle().Subject.Url.FullUri;
            url.Should().StartWith(ArxivProxy.BaseUrl);
            url.Should().Contain("id_list=2610.36207%2C2610.02945").And.Contain("max_results=2");
            _requests[0].Headers.Get("User-Agent").Should().Contain("mailto:scholarr@example.org");
        }

        [Test]
        public void should_ask_for_at_most_100_ids_at_a_time()
        {
            Subject.GetEntries(Enumerable.Range(1, 250).Select(i => $"2601.{i:D5}"));

            _requests.Should().HaveCount(3);
            _requests[0].Url.FullUri.Should().Contain("max_results=100");
            _requests[2].Url.FullUri.Should().Contain("max_results=50");
        }

        [Test]
        public void should_not_call_arxiv_without_ids()
        {
            Subject.GetEntries(new[] { "not an id" }).Should().BeEmpty();

            Mocker.GetMock<IProviderHttpClient>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_leave_out_error_entries()
        {
            GivenResponse(ErrorFeed);

            Subject.GetEntries(new[] { "2601.00001" }).Should().BeEmpty();
        }

        [Test]
        public void should_keep_to_one_request_every_3_seconds_on_one_connection()
        {
            ArxivProxy.Limits.MinInterval.Should().BeGreaterOrEqualTo(TimeSpan.FromSeconds(3));
            ArxivProxy.Limits.MaxConcurrent.Should().Be(1);
        }

        [Test]
        public void should_parse_entry()
        {
            var entry = ArxivProxy.ParseFeed(Fixture("search-tao.xml")).Single(e => e.Id == "2610.36207");

            entry.Version.Should().Be(1);
            entry.Title.Should().Be("On the diameter and distribution of Sidon sets");
            entry.Summary.Should().StartWith("A Sidon set is a set").And.NotContain("\n");
            entry.Published.Should().Be(new DateTime(2026, 10, 26, 19, 42, 59, DateTimeKind.Utc));
            entry.Authors.Should().Equal("Daniel Carter", "Kevin O'Bryant", "Terence Tao");
            entry.Categories.Should().Contain("math.CO");
            entry.PrimaryCategory.Should().Be("math.CO");
            entry.Comment.Should().Be("33 pages, 9 figures");
            entry.AbstractUrl.Should().Be("https://arxiv.org/abs/2610.36207v1");
            entry.PdfUrl.Should().Be("https://arxiv.org/pdf/2610.36207v1");
        }
    }
}
