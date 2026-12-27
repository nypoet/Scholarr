using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MetadataSource.OpenAlex
{
    [TestFixture]
    public class OpenAlexProviderFixture : CoreTest<OpenAlexProvider>
    {
        private AuthorResource _tao;
        private List<WorkResource> _works;

        [SetUp]
        public void Setup()
        {
            var dir = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Metadata", "openalex");
            _tao = OpenAlexProxy.Deserialize<AuthorResource>(File.ReadAllText(Path.Combine(dir, "author-tao.json")));
            _works = OpenAlexProxy.Deserialize<ListResource<WorkResource>>(File.ReadAllText(Path.Combine(dir, "works-tao.json"))).Results;

            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns("test-key");
        }

        private Mock<IOpenAlexProxy> Proxy => Mocker.GetMock<IOpenAlexProxy>();

        private static ListResource<WorkResource> Page(IEnumerable<WorkResource> works, string next) =>
            new () { Meta = new ListMetaResource { NextCursor = next }, Results = works.ToList() };

        private void GivenNoKey()
        {
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.OpenAlexApiKey).Returns(string.Empty);
        }

        [Test]
        public void without_a_key_searches_should_be_empty_and_make_no_requests()
        {
            GivenNoKey();

            Subject.SearchForNewResearcher("Terence Tao").Should().BeEmpty();
            Subject.SearchForNewWork("Compressed sensing", null).Should().BeEmpty();
            Subject.SearchForNewEntity("0000-0002-0140-7641").Should().BeEmpty();

            Proxy.VerifyNoOtherCalls();
            Mocker.GetMock<IHttpClient>().VerifyNoOtherCalls();
        }

        [Test]
        public void without_a_key_lookups_should_fail_as_provider_error_not_as_not_found()
        {
            // Refresh treats "not found" as a reason to delete; a provider error never is
            GivenNoKey();

            Assert.Throws<MetadataProviderException>(() => Subject.GetResearcherInfo("A5066728260"));
            Assert.Throws<MetadataProviderException>(() => Subject.GetWorkInfo("W1"));
            Proxy.VerifyNoOtherCalls();
        }

        [Test]
        public void changed_authors_should_be_null_so_refresh_falls_back_to_its_schedule()
        {
            Subject.GetChangedResearchers(DateTime.UtcNow.AddDays(-1)).Should().BeNull();
        }

        [Test]
        public void should_get_researcher_with_works_from_every_page()
        {
            Proxy.Setup(p => p.GetResearcher("A5066728260")).Returns(_tao);
            Proxy.Setup(p => p.GetWorksByResearcher(_tao.Id, "*", 200)).Returns(Page(_works.Take(2), "page2"));
            Proxy.Setup(p => p.GetWorksByResearcher(_tao.Id, "page2", 200)).Returns(Page(_works.Skip(2), null));

            var researcher = Subject.GetResearcherInfo("A5066728260");

            researcher.Name.Should().Be("Terence Tao");
            researcher.Works.Value.Select(b => b.ForeignWorkId).Should().Equal(_works.Select(w => OpenAlexProxy.ShortId(w.Id)));
        }

        [Test]
        public void should_stop_paging_at_the_works_cap()
        {
            var page = Enumerable.Range(1, 200).Select(i => new WorkResource { Id = $"https://openalex.org/W{i}" }).ToList();
            Proxy.Setup(p => p.GetResearcher(It.IsAny<string>())).Returns(_tao);
            Proxy.Setup(p => p.GetWorksByResearcher(_tao.Id, It.IsAny<string>(), 200)).Returns(Page(page, "more"));

            Subject.GetResearcherInfo("A5066728260").Works.Value.Should().HaveCount(OpenAlexProvider.MaxWorksPerResearcher);

            Proxy.Verify(p => p.GetWorksByResearcher(_tao.Id, It.IsAny<string>(), 200), Times.Exactly(OpenAlexProvider.MaxWorksPerResearcher / 200));
        }

        [Test]
        public void should_stop_paging_on_an_empty_page()
        {
            Proxy.Setup(p => p.GetResearcher(It.IsAny<string>())).Returns(_tao);
            Proxy.Setup(p => p.GetWorksByResearcher(_tao.Id, It.IsAny<string>(), 200)).Returns(Page(new List<WorkResource>(), "more"));

            Subject.GetResearcherInfo("A5066728260").Works.Value.Should().BeEmpty();
            Proxy.Verify(p => p.GetWorksByResearcher(_tao.Id, It.IsAny<string>(), 200), Times.Once());
        }

        [Test]
        public void unknown_researcher_should_be_not_found()
        {
            Assert.Throws<ResearcherNotFoundException>(() => Subject.GetResearcherInfo("A1"));
        }

        [TestCase("0000-0002-0140-7641")]
        [TestCase("https://orcid.org/0000-0002-0140-7641")]
        [TestCase(" orcid:0000-0002-0140-7641 ")]
        public void should_find_researcher_by_orcid(string term)
        {
            Proxy.Setup(p => p.GetResearcher("orcid:0000-0002-0140-7641")).Returns(_tao);

            Subject.SearchForNewResearcher(term).Single().Metadata.Value.ForeignResearcherId.Should().Be("A5066728260");
            Proxy.Verify(p => p.SearchResearchers(It.IsAny<string>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_find_researcher_by_openalex_id_and_search_by_name()
        {
            Proxy.Setup(p => p.GetResearcher("A5066728260")).Returns(_tao);
            Proxy.Setup(p => p.SearchResearchers("Terence Tao", 10)).Returns(new List<AuthorResource> { _tao });

            Subject.SearchForNewResearcher("https://openalex.org/A5066728260").Should().ContainSingle();
            Subject.SearchForNewResearcher("Terence Tao").Should().ContainSingle(a => a.Name == "Terence Tao");
        }

        [TestCase("10.1109/TIT.2005.862083")]
        [TestCase("https://doi.org/10.1109/tit.2005.862083")]
        [TestCase("doi:10.1109/TIT.2005.862083")]
        public void should_find_work_by_doi(string term)
        {
            Proxy.Setup(p => p.GetWork("doi:10.1109/tit.2005.862083")).Returns(_works.First(w => w.Authorships.Any()));

            var work = Subject.SearchForNewWork(term, null).Single();

            work.ResearcherMetadata.Value.Name.Should().NotBeNullOrWhiteSpace();
            work.Researcher.Value.Metadata.Value.Should().Be(work.ResearcherMetadata.Value);
        }

        [Test]
        public void should_search_works_by_title_and_author_and_leave_out_works_without_authors()
        {
            var noResearchers = new WorkResource { Id = "https://openalex.org/W1", Title = "Orphan" };
            Proxy.Setup(p => p.SearchWorks("Compressed sensing Tao", 10)).Returns(_works.Take(2).Append(noResearchers).ToList());

            Subject.SearchForNewWork("Compressed sensing", "Tao").Should().HaveCount(2).And.NotContain(b => b.Title == "Orphan");
        }

        [Test]
        public void entity_search_should_return_researchers_then_works()
        {
            Proxy.Setup(p => p.SearchResearchers("Tao", 10)).Returns(new List<AuthorResource> { _tao });
            Proxy.Setup(p => p.SearchWorks("Tao", 10)).Returns(_works.Take(1).ToList());

            var results = Subject.SearchForNewEntity("Tao");

            results.Should().HaveCount(2);
            results[0].Should().BeOfType<Researcher>();
            results[1].Should().BeOfType<Work>();
        }

        [Test]
        public void work_info_should_belong_to_the_first_author_already_in_the_library()
        {
            var record = _works.First(w => w.Authorships.Count(a => a.Author?.Id != null) > 1);
            var second = OpenAlexProxy.ShortId(record.Authorships.Where(a => a.Author?.Id != null).ElementAt(1).Author.Id);

            Proxy.Setup(p => p.GetWork("W1")).Returns(record);
            Mocker.GetMock<IResearcherService>().Setup(s => s.FindById(second)).Returns(new Researcher());

            var info = Subject.GetWorkInfo("W1");

            info.Item1.Should().Be(second);
            info.Item2.ResearcherMetadata.Value.ForeignResearcherId.Should().Be(second);
            info.Item3.Should().Contain(m => m.ForeignResearcherId == second);
        }

        [Test]
        public void work_info_should_default_to_the_first_author()
        {
            var record = _works.First(w => w.Authorships.Any());
            Proxy.Setup(p => p.GetWork("W1")).Returns(record);

            Subject.GetWorkInfo("W1").Item1.Should().Be(OpenAlexProxy.ShortId(record.Authorships.First(a => a.Author?.Id != null).Author.Id));
        }

        [Test]
        public void search_result_should_show_the_work_under_an_researcher_already_in_the_library()
        {
            var record = _works.First(w => w.Authorships.Count(a => a.Author?.Id != null) > 1);
            var researchers = record.Authorships.Where(a => a.Author?.Id != null).Select(a => OpenAlexProxy.ShortId(a.Author.Id)).ToList();
            Proxy.Setup(p => p.SearchWorks("Compressed sensing", 10)).Returns(new List<WorkResource> { record });

            Subject.SearchForNewWork("Compressed sensing", null).Single().ResearcherMetadata.Value.ForeignResearcherId.Should().Be(researchers[0]);

            Mocker.GetMock<IResearcherService>().Setup(s => s.FindById(researchers[1])).Returns(new Researcher());

            var work = Subject.SearchForNewWork("Compressed sensing", null).Single();
            work.ResearcherMetadata.Value.ForeignResearcherId.Should().Be(researchers[1]);
            work.Researcher.Value.Metadata.Value.Should().Be(work.ResearcherMetadata.Value);
        }

        [Test]
        public void should_look_up_works_for_file_matching_by_doi_or_openalex_id()
        {
            var record = _works.First(w => w.Authorships.Any());
            Proxy.Setup(p => p.GetWork("doi:10.1109/tit.2005.862083")).Returns(record);
            Proxy.Setup(p => p.GetWork("W2145096794")).Returns(record);

            Subject.SearchByDoi("10.1109/TIT.2005.862083").Should().ContainSingle();
            Subject.SearchByOpenAlexId("W2145096794").Should().ContainSingle();

            Subject.SearchByDoi("not a doi").Should().BeEmpty();
            Subject.SearchByOpenAlexId("656").Should().BeEmpty();
            Proxy.Verify(p => p.SearchWorks(It.IsAny<string>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void unknown_work_should_be_not_found()
        {
            Assert.Throws<WorkNotFoundException>(() => Subject.GetWorkInfo("W1"));
        }
    }
}
