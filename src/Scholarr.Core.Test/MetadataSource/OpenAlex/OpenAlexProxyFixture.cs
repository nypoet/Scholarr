using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http;
using Scholarr.Core.Configuration;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.OpenAlex
{
    // Uses the real OpenAlex responses in Files/Metadata/openalex; makes no network calls
    [TestFixture]
    public class OpenAlexProxyFixture : CoreTest<OpenAlexProxy>
    {
        private List<HttpRequest> _requests;

        [SetUp]
        public void Setup()
        {
            _requests = new List<HttpRequest>();

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("test-key");
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.MetadataContactEmail).Returns("scholarr@example.org");
        }

        private void GivenResponse(string fixture, HttpStatusCode status = HttpStatusCode.OK)
        {
            var content = fixture == null
                ? "{}"
                : File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "openalex", fixture));

            Mocker.GetMock<IProviderHttpClient>()
                .Setup(c => c.Execute(OpenAlexProxy.Limits, It.IsAny<HttpRequest>()))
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

        // #79: no request once the free budget and today's prepaid cap are used up
        [Test]
        public void should_not_call_openalex_while_the_budget_is_paused()
        {
            GivenResponse("author-tao.json");
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.MetadataPaused).Returns(true);
            Mocker.GetMock<IOpenAlexBudget>().SetupGet(b => b.Current).Returns(new OpenAlexBudgetStatus { ResetsAt = new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc) });

            Assert.Throws<MetadataProviderException>(() => Subject.GetResearcher("A5066728260"))
                .Message.Should().Be("Today's OpenAlex budget is used up; requests resume at 2026-12-16 00:00:00Z");

            _requests.Should().BeEmpty();
        }

        [Test]
        public void every_response_should_update_the_budget()
        {
            GivenResponse("author-tao.json");

            Subject.GetResearcher("A5066728260");

            Mocker.GetMock<IOpenAlexBudget>().Verify(b => b.Update(It.IsAny<HttpHeader>()), Times.Once());
        }

        [Test]
        public void should_get_researcher_by_orcid()
        {
            GivenResponse("author-tao.json");

            var author = Subject.GetResearcher("orcid:0000-0002-0140-7641");

            author.DisplayName.Should().Be("Terence Tao");
            author.Orcid.Should().Be("https://orcid.org/0000-0002-0140-7641");
            author.Id.Should().StartWith("https://openalex.org/A");
            author.WorksCount.Should().BeGreaterThan(0);
            author.SummaryStats.HIndex.Should().BeGreaterThan(0);

            _requests.Single().Url.Path.Should().Be("/authors/orcid:0000-0002-0140-7641");
        }

        [Test]
        public void should_send_key_and_user_agent_with_contact_address()
        {
            GivenResponse("author-tao.json");

            Subject.GetResearcher("https://openalex.org/A5066728260");

            var request = _requests.Single();
            request.Url.Path.Should().Be("/authors/A5066728260");
            request.Url.Query.Should().Contain("api_key=test-key");
            request.Headers.GetSingleValue("User-Agent").Should().MatchRegex(@"^Scholarr/[\d.]+ \(\+https://github\.com/nypoet/Scholarr; mailto:scholarr@example\.org\)$");
        }

        [Test]
        public void should_search_authors()
        {
            GivenResponse("authors-search-bengio.json");

            var authors = Subject.SearchResearchers("Yoshua Bengio");

            authors.Should().NotBeEmpty();
            authors.Should().Contain(a => a.DisplayName == "Yoshua Bengio" && a.Orcid != null);
            _requests.Single().Url.Query.Should().Contain("search=Yoshua");
        }

        [Test]
        public void should_find_works_that_match_a_search_newest_first()
        {
            GivenResponse("works-tao.json");

            Subject.FindWorks("type:article", "lattice", "*", 200).Results.Should().NotBeEmpty();

            _requests.Single().Url.Path.Should().Be("/works");
            _requests.Single().Url.Query.Should().Contain("filter=type%3Aarticle").And.Contain("search=lattice").And.Contain("sort=publication_date%3Adesc");
        }

        [Test]
        public void should_get_a_page_of_works_with_their_fields()
        {
            GivenResponse("works-tao.json");

            var page = Subject.GetWorksByResearcher("A5066728260");

            page.Meta.Count.Should().BeGreaterThan(0);
            page.Results.Should().NotBeEmpty();
            page.Results.Should().OnlyContain(w => w.Id.StartsWith("https://openalex.org/W") && w.Title != null);
            page.Results.Should().Contain(w => w.Doi != null && w.Authorships.Any() && w.Locations.Any(l => l.Version != null));
            page.Results.Should().Contain(w => w.PrimaryLocation.Source.DisplayName != null && w.Biblio != null);

            _requests.Single().Url.Query.Should().Contain("filter=author.id%3AA5066728260").And.Contain("cursor=");
        }

        [Test]
        public void should_split_doi_lookups_into_batches_of_100()
        {
            GivenResponse("works-by-doi.json");

            var dois = Enumerable.Range(1, 150).Select(i => $"https://doi.org/10.1234/Example.{i}").ToList();

            Subject.GetWorksByDoi(dois.Concat(dois));

            _requests.Should().HaveCount(2);
            _requests[0].Url.Query.Should().Contain("per_page=100").And.Contain("10.1234%2Fexample.1%7C");
            _requests[1].Url.Query.Should().Contain("per_page=50");
            _requests.Should().OnlyContain(r => !r.Url.Query.Contains("doi.org"));
        }

        [Test]
        public void should_return_null_when_not_found()
        {
            GivenResponse(null, HttpStatusCode.NotFound);

            Subject.GetWork("W1").Should().BeNull();
        }

        [Test]
        public void should_refuse_to_call_without_a_key()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns(string.Empty);

            Assert.Throws<MetadataProviderException>(() => Subject.SearchResearchers("Terence Tao"));

            Mocker.GetMock<IProviderHttpClient>().Verify(c => c.Execute(It.IsAny<ProviderLimits>(), It.IsAny<HttpRequest>()), Times.Never());
        }

        [TestCase("https://doi.org/10.1109/TIT.2005.862083", "10.1109/tit.2005.862083")]
        [TestCase("doi:10.1109/TIT.2005.862083", "10.1109/tit.2005.862083")]
        [TestCase(" 10.1109/tit.2005.862083 ", "10.1109/tit.2005.862083")]
        public void should_normalise_dois(string doi, string expected)
        {
            OpenAlexProxy.BareDoi(doi).Should().Be(expected);
        }
    }
}
