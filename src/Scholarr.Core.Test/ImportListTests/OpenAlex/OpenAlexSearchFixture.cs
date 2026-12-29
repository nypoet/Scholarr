using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.ImportLists;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.ImportLists.OpenAlex;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Test.Framework;
using Scholarr.Core.Validation;

namespace Scholarr.Core.Test.ImportListTests.OpenAlex
{
    [TestFixture]
    public class OpenAlexSearchFixture : CoreTest<OpenAlexSearch>
    {
        private OpenAlexSearchSettings _settings;
        private List<string> _library;
        private List<string> _excluded;
        private string _filter;
        private string _search;

        [SetUp]
        public void Setup()
        {
            _settings = new OpenAlexSearchSettings { Institution = "Fordham University", PublishedSince = "2026-12-01" };
            _library = new List<string>();
            _excluded = new List<string>();
            Mocker.SetConstant<IListPapers>(Mocker.Resolve<ListPapers>());
            Subject.Definition = new ImportListDefinition { Id = 1, Name = "Fordham", Settings = _settings };

            GivenNames("institutions", ("I164389053", "Fordham University"));
            GivenPages(new[] { Work("W1", "A1"), Work("W2", "A2"), Work("W3", "A3") });

            Mocker.GetMock<IResearcherService>().Setup(s => s.GetAllResearchers()).Returns(new List<Researcher>());
            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetWorksForRefresh(0, It.IsAny<List<string>>()))
                .Returns((int _, List<string> ids) => ids.Intersect(_library).Select(id => new Work { ForeignWorkId = id }).ToList());
            Mocker.GetMock<IImportListExclusionService>()
                .Setup(s => s.FindByForeignId(It.IsAny<List<string>>()))
                .Returns((List<string> ids) => ids.Intersect(_excluded).Select(id => new ImportListExclusion { ForeignId = id }).ToList());
        }

        private static WorkResource Work(string id, params string[] researchers)
        {
            return new WorkResource
            {
                Id = "https://openalex.org/" + id,
                Title = "Paper " + id,
                Authorships = researchers.Select(a => new AuthorshipResource { Author = new AuthorRefResource { Id = "https://openalex.org/" + a, DisplayName = "Researcher " + a } }).ToList()
            };
        }

        private void GivenNames(string kind, params (string Id, string Name)[] names)
        {
            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.FindByName(kind, It.IsAny<string>()))
                .Returns(names.Select(n => new NamedResource { Id = "https://openalex.org/" + n.Id, DisplayName = n.Name }).ToList());
        }

        private void GivenPages(params WorkResource[][] pages)
        {
            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.FindWorks(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Callback<string, string, string, int>((filter, search, _, _) => (_filter, _search) = (filter, search))
                .Returns((string _, string _, string cursor, int _) =>
                {
                    var page = cursor == "*" ? 0 : int.Parse(cursor);

                    return new ListResource<WorkResource>
                    {
                        Meta = new ListMetaResource { Count = pages.Sum(p => p.Length), NextCursor = page + 1 < pages.Length ? (page + 1).ToString() : null },
                        Results = pages[page].ToList()
                    };
                });
        }

        private List<string> Fetch()
        {
            return Subject.Fetch().Select(i => i.WorkForeignId).ToList();
        }

        [Test]
        public void should_list_matching_papers_under_their_first_author()
        {
            var papers = Subject.Fetch();

            papers.Select(p => p.WorkForeignId).Should().Equal("W1", "W2", "W3");
            papers.First().Should().BeEquivalentTo(new { ImportListId = 1, Researcher = "Researcher A1", ResearcherForeignId = "A1", Work = "Paper W1", ListWorks = ListWorksTypes.Added });
        }

        [Test]
        public void should_file_a_paper_under_an_researcher_in_the_library()
        {
            GivenPages(new[] { Work("W1", "A1", "A2") });
            Mocker.GetMock<IResearcherService>().Setup(s => s.GetAllResearchers()).Returns(new List<Researcher> { new Researcher { Metadata = new ResearcherMetadata { ForeignResearcherId = "A2" } } });

            Subject.Fetch().Single().ResearcherForeignId.Should().Be("A2");
        }

        [Test]
        public void should_add_the_rest_at_later_checks()
        {
            GivenPages(new[] { Work("W1", "A1"), Work("W2", "A2") }, new[] { Work("W3", "A3"), Work("W4", "A4") }, new[] { Work("W5", "A5") });
            _settings.MaxPapers = 2;

            var checks = new List<string>();

            for (var i = 0; i < 4; i++)
            {
                var found = Fetch();
                checks.Add(string.Join(" ", found));
                _library.AddRange(found);
            }

            checks.Should().Equal("W1 W2", "W3 W4", "W5", string.Empty);
        }

        [Test]
        public void should_leave_out_excluded_papers_and_researchers_and_merged_preprints()
        {
            _excluded.AddRange(new[] { "W1", "A2" });
            Mocker.GetMock<IMergedWorks>().Setup(m => m.PublishedWork("W3")).Returns(new Work { ForeignWorkId = "W9" });

            Fetch().Should().BeEmpty();
        }

        [Test]
        public void should_leave_out_papers_without_authors()
        {
            GivenPages(new[] { Work("W1"), Work("W2", "A2") });

            Fetch().Should().Equal("W2");
        }

        [Test]
        public void should_stop_at_the_newest_papers_of_a_very_broad_search()
        {
            GivenPages(Enumerable.Range(1, OpenAlexSearch.MaxPages + 5).Select(i => new[] { Work("W" + i, "A1") }).ToArray());
            _library.AddRange(Enumerable.Range(1, OpenAlexSearch.MaxPages).Select(i => "W" + i));

            Fetch().Should().BeEmpty();
        }

        [Test]
        public void should_wait_longer_after_a_failure()
        {
            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.FindWorks(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Throws(new MetadataProviderException("Today's OpenAlex budget is used up"));

            Assert.Throws<MetadataProviderException>(() => Subject.Fetch());

            Mocker.GetMock<IImportListStatusService>().Verify(s => s.RecordFailure(1, It.IsAny<TimeSpan>()), Times.Once());
            Mocker.GetMock<IImportListStatusService>().Verify(s => s.RecordSuccess(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_combine_every_box_and_the_link()
        {
            _settings.Words = "\"smart contract\", privacy | security";
            _settings.Journal = "1556-6013";
            _settings.Link = "https://openalex.org/works?page=1&filter=type%3Aarticle,open_access.is_oa:true&search=lattice%20cryptography&sort=cited_by_count:desc";

            Fetch();

            _filter.Should().StartWith("type:article,open_access.is_oa:true,title_and_abstract.search:\"smart contract\" privacy security," +
                "primary_location.source.issn:1556-6013,authorships.institutions.lineage:I164389053,from_publication_date:2026-12-01,to_publication_date:");
            _search.Should().Be("lattice cryptography");
        }

        [Test]
        public void should_prefer_the_journal_with_exactly_that_name()
        {
            _settings.Institution = null;
            _settings.Journal = "nature";
            GivenNames("sources", ("S1", "Nature Communications"), ("S2", "Nature"));

            Fetch();

            _filter.Should().StartWith("primary_location.source.id:S2,");
        }

        [Test]
        public void test_should_say_how_many_papers_match_without_failing()
        {
            var result = (ScholarrValidationResult)Subject.Test();

            result.IsValid.Should().BeTrue();
            result.Warnings.Should().OnlyContain(w => w.IsInfo);
            result.Warnings.Select(w => w.PropertyName + ": " + w.ErrorMessage).Should().Equal("Institution: Uses Fordham University", "PublishedSince: 3 papers match");
        }

        [Test]
        public void test_should_explain_an_unknown_name()
        {
            GivenNames("institutions");

            Subject.Test().Errors.Should().ContainSingle(e => e.PropertyName == "Institution" && e.ErrorMessage == "OpenAlex knows no institution called \"Fordham University\"");
        }

        [Test]
        public void test_should_pass_on_why_openalex_refuses_a_link()
        {
            _settings.Link = "https://openalex.org/works?filter=foo:bar";

            var request = new HttpRequest("https://api.openalex.org/works");
            var response = new HttpResponse(request, new HttpHeader(), "{\"error\":\"Invalid query parameters error.\",\"message\":\"foo is not a valid field. Valid fields are: type\"}", HttpStatusCode.BadRequest);
            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.FindWorks(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()))
                .Throws(new HttpException(request, response));

            ((ScholarrValidationResult)Subject.Test()).Errors.Should().ContainSingle(e => e.PropertyName == "Link" && e.ErrorMessage == "OpenAlex can't use this search: foo is not a valid field");
        }

        [TestCase("https://openalex.org/works?filter=type:article", true)]
        [TestCase("https://api.openalex.org/works?search=blockchain", true)]
        [TestCase("https://openalex.org/works", false)]
        [TestCase("https://openalex.org/works/W2105876213", false)]
        [TestCase("https://openalex.org/authors?filter=has_orcid:true", false)]
        [TestCase("https://openalex.org.example.com/works?filter=type:article", false)]
        [TestCase("https://api.openalex.org/works?filter=type:article&api_key=abc", false)]
        [TestCase("blockchain", false)]
        public void should_only_accept_links_to_a_search_for_works(string link, bool valid)
        {
            new OpenAlexSearchSettings { Link = link }.Validate().IsValid.Should().Be(valid);
        }

        [TestCase("Fordham", "2026-12-01", 100, true)]
        [TestCase("", "2026-12-01", 100, false)]
        [TestCase("Fordham", "12/01/2026", 100, false)]
        [TestCase("Fordham", null, 100, false)]
        [TestCase("Fordham", "2026-12-01", 0, false)]
        public void should_need_something_to_search_for_a_date_and_a_limit(string institution, string since, int max, bool valid)
        {
            new OpenAlexSearchSettings { Institution = institution, PublishedSince = since, MaxPapers = max }.Validate().IsValid.Should().Be(valid);
        }
    }
}
