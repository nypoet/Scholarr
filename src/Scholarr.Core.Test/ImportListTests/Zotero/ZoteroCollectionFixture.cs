using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.ImportLists;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.ImportLists.OpenAlex;
using Scholarr.Core.ImportLists.Zotero;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Notifications.Zotero;
using Scholarr.Core.Test.Framework;
using Scholarr.Core.Test.NotificationTests.ZoteroTests;

namespace Scholarr.Core.Test.ImportListTests.Zotero
{
    [TestFixture]
    public class ZoteroCollectionFixture : CoreTest<ZoteroCollection>
    {
        private ZoteroCollectionSettings _settings;
        private List<string> _library;
        private List<string> _excluded;
        private PretendZotero _zotero;
        private Dictionary<string, WorkResource> _openAlex;
        private List<ZoteroListEntry> _noted;

        [SetUp]
        public void Setup()
        {
            _settings = new ZoteroCollectionSettings { ApiKey = "good", Collection = "users/123/AAAA" };
            _library = new List<string>();
            _excluded = new List<string>();
            _zotero = new PretendZotero();
            _openAlex = new Dictionary<string, WorkResource>();
            _noted = new List<ZoteroListEntry>();

            Mocker.SetConstant<IProviderHttpClient>(_zotero);
            Mocker.SetConstant<IZoteroProxy>(Mocker.Resolve<ZoteroProxy>());
            Mocker.SetConstant<IListPapers>(Mocker.Resolve<ListPapers>());

            _zotero.Collections.Add(new JObject { ["key"] = "AAAA", ["name"] = "Thesis", ["parentCollection"] = false });

            Mocker.GetMock<IZoteroListEntryRepository>()
                .Setup(r => r.FindByList(1)).Returns(() => _noted.ToList());
            Mocker.GetMock<IZoteroListEntryRepository>()
                .Setup(r => r.InsertMany(It.IsAny<IList<ZoteroListEntry>>()))
                .Callback<IList<ZoteroListEntry>>(items => _noted.AddRange(items));
            Mocker.GetMock<IZoteroListEntryRepository>()
                .Setup(r => r.DeleteMany(It.IsAny<List<ZoteroListEntry>>()))
                .Callback<List<ZoteroListEntry>>(items => items.ForEach(e => _noted.Remove(e)));

            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.GetWorksByDoi(It.IsAny<IEnumerable<string>>()))
                .Returns((IEnumerable<string> dois) => dois.Where(_openAlex.ContainsKey).Select(doi => _openAlex[doi]).ToList());

            Mocker.GetMock<IResearcherService>().Setup(s => s.GetAllResearchers()).Returns(new List<Researcher>());
            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetWorksForRefresh(0, It.IsAny<List<string>>()))
                .Returns((int _, List<string> ids) => ids.Intersect(_library).Select(id => new Work { ForeignWorkId = id }).ToList());
            Mocker.GetMock<IImportListExclusionService>()
                .Setup(s => s.FindByForeignId(It.IsAny<List<string>>()))
                .Returns((List<string> ids) => ids.Intersect(_excluded).Select(id => new ImportListExclusion { ForeignId = id }).ToList());

            Subject.Definition = new ImportListDefinition { Id = 1, Name = "Thesis", Settings = _settings };
        }

        private JObject GivenPaper(string id)
        {
            _openAlex["10.1000/" + id] = new WorkResource
            {
                Id = "https://openalex.org/W" + id,
                Title = "Paper " + id,
                Doi = "https://doi.org/10.1000/" + id,
                Authorships = new List<AuthorshipResource> { new AuthorshipResource { Author = new AuthorRefResource { Id = "https://openalex.org/A1", DisplayName = "Author 1" } } }
            };

            return _zotero.Add("journalArticle", ("title", "Paper " + id), ("DOI", "10.1000/" + id), ("collections", new JArray("AAAA")));
        }

        private List<string> Fetch() => Subject.Fetch().Select(i => i.WorkForeignId).ToList();

        [Test]
        public void should_find_papers_in_the_collection()
        {
            GivenPaper("1");
            GivenPaper("2");
            _zotero.Add("journalArticle", ("title", "Paper 3"), ("DOI", "10.1000/1"), ("collections", new JArray()));

            Fetch().Should().Equal("W1", "W2");
        }

        [Test]
        public void should_leave_out_works_already_in_the_library_and_excluded_works()
        {
            GivenPaper("1");
            GivenPaper("2");
            GivenPaper("3");

            _library.Add("W1");
            _excluded.Add("W2");

            Fetch().Should().Equal("W3");
        }

        [Test]
        public void should_add_later_papers_only_when_the_box_is_not_ticked()
        {
            _settings.AddExisting = false;

            GivenPaper("1");
            GivenPaper("2");

            Fetch().Should().BeEmpty();

            GivenPaper("3");

            Fetch().Should().Equal("W3");
            Fetch().Should().Equal("W3");
        }

        [Test]
        public void should_find_papers_added_after_an_empty_first_check()
        {
            _settings.AddExisting = false;

            Fetch().Should().BeEmpty();

            GivenPaper("1");

            Fetch().Should().Equal("W1");
        }

        [Test]
        public void should_treat_a_paper_taken_out_and_put_back_as_new()
        {
            _settings.AddExisting = false;

            GivenPaper("1");
            Fetch().Should().BeEmpty();

            _zotero.Items.Values.First()["collections"] = new JArray();
            Fetch().Should().BeEmpty();

            _zotero.Items.Values.First()["collections"] = new JArray("AAAA");
            Fetch().Should().Equal("W1");
        }

        [Test]
        public void should_not_find_papers_in_a_collection_added_later_on_the_first_check()
        {
            _settings.AddExisting = false;

            GivenPaper("1");
            Fetch().Should().BeEmpty();

            _zotero.Collections.Add(new JObject { ["key"] = "BBBB", ["name"] = "Lab", ["parentCollection"] = false });
            _zotero.Items.Values.First()["collections"] = new JArray("BBBB");
            _settings.Collection = "users/123/BBBB";

            Fetch().Should().BeEmpty();
        }

        [Test]
        public void should_find_an_arxiv_preprint()
        {
            _openAlex["10.48550/arxiv.2301.00001"] = new WorkResource
            {
                Id = "https://openalex.org/Wpreprint",
                Title = "P",
                Doi = "https://doi.org/10.48550/arxiv.2301.00001",
                Authorships = new List<AuthorshipResource> { new AuthorshipResource { Author = new AuthorRefResource { Id = "https://openalex.org/A1", DisplayName = "Author 1" } } }
            };

            _zotero.Add("preprint", ("title", "P"), ("archiveID", "arXiv:2301.00001"), ("collections", new JArray("AAAA")));

            Fetch().Should().Equal("Wpreprint");
        }

        [Test]
        public void should_skip_papers_openalex_doesnt_know_and_those_without_a_doi_still_finding_a_third()
        {
            GivenPaper("1");
            _zotero.Add("journalArticle", ("title", "No DOI"), ("collections", new JArray("AAAA")));
            _zotero.Add("journalArticle", ("title", "Unknown"), ("DOI", "10.9999/unknown"), ("collections", new JArray("AAAA")));

            Fetch().Should().Equal("W1");
        }

        [Test]
        public void should_give_at_most_a_hundred_papers()
        {
            Enumerable.Range(1, 120).ToList().ForEach(i => GivenPaper(i.ToString()));

            Fetch().Should().HaveCount(100);
        }

        [Test]
        public void should_throw_and_record_failure_with_a_wrong_key()
        {
            _settings.ApiKey = "wrong";

            Assert.Throws<ZoteroException>(() => Subject.Fetch());

            Mocker.GetMock<IImportListStatusService>().Verify(s => s.RecordFailure(1, It.IsAny<TimeSpan>()), Times.Once());
        }

        [Test]
        public void should_throw_when_the_collection_is_gone()
        {
            _zotero.Collections.Clear();

            Assert.Throws<ZoteroException>(() => Subject.Fetch()).Message.Should().Contain("no longer in Zotero");
        }

        [Test]
        public void should_only_read_from_zotero()
        {
            GivenPaper("1");

            Fetch();

            _zotero.Requests.Should().NotBeEmpty().And.OnlyContain(r => r.StartsWith("GET"));
        }

        [Test]
        public void should_offer_collections_with_a_read_only_key()
        {
            _zotero.MayWrite = false;

            var options = JObject.FromObject(Subject.RequestAction("getCollections", null))["options"].Select(o => o.Value<string>("value"));

            options.Should().Equal("users/123/AAAA");
        }
    }
}
