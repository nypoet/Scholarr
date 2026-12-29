using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Scholarr.Common.Cache;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Notifications;
using Scholarr.Core.Notifications.Zotero;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.NotificationTests.ZoteroTests
{
    [TestFixture]
    public class ZoteroFixture : CoreTest<Zotero>
    {
        private PretendZotero _zotero;
        private ZoteroProxy _proxy;
        private ZoteroSettings _settings;
        private CslItem _paper;
        private List<TimeSpan> _waits;

        [SetUp]
        public void Setup()
        {
            _zotero = new PretendZotero();
            _waits = new List<TimeSpan>();
            _settings = new ZoteroSettings { ApiKey = "good" };
            _paper = new CslItem
            {
                Type = "article-journal",
                CitationKey = "lonzettaSecurity2018",
                Title = "Security Vulnerabilities in <i>Bluetooth</i> Technology",
                Author = new List<CslName> { CslName.From("Angela M. Lonzetta"), CslName.From("Thaier S. Hayajneh") },
                Issued = new CslDate { DateParts = new List<List<int>> { new () { 2018, 7, 9 } } },
                ContainerTitle = "Journal of Sensor and Actuator Networks",
                Volume = "7",
                Issue = "3",
                Page = "28",
                Doi = "10.3390/jsan7030028",
                Note = "arXiv:1807.00001"
            };

            Mocker.GetMock<ICitationExportService>().Setup(s => s.ExportByWork(new List<int> { 5 })).Returns(() => new Dictionary<int, CslItem> { { 5, _paper } });
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(It.IsAny<IEnumerable<int>>())).Returns(new List<WorkVersion> { new () { WorkId = 5, Overview = "Bluetooth is a key component." } });

            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IProviderHttpClient>(_zotero);
            _proxy = Mocker.Resolve<ZoteroProxy>();
            _proxy.Sleep = _waits.Add;
            Mocker.SetConstant<IZoteroProxy>(_proxy);
            Mocker.SetConstant<IZoteroService>(Mocker.Resolve<ZoteroService>());
            Subject.Definition = new NotificationDefinition { Settings = _settings };
        }

        private ZoteroResult Send()
        {
            return Mocker.Resolve<IZoteroService>().Send(_settings, new List<int> { 5 })[5];
        }

        [Test]
        public void should_add_an_imported_paper_once()
        {
            Subject.OnReleaseImport(new WorkDownloadMessage { Work = new Work { Id = 5 } });

            var item = _zotero.Items.Values.Should().ContainSingle().Subject;
            item.Value<string>("itemType").Should().Be("journalArticle");
            item.Value<string>("title").Should().Be(_paper.Title);
            item.Value<string>("abstractNote").Should().Be("Bluetooth is a key component.");
            item.Value<string>("publicationTitle").Should().Be("Journal of Sensor and Actuator Networks");
            item.Value<string>("volume").Should().Be("7");
            item.Value<string>("issue").Should().Be("3");
            item.Value<string>("pages").Should().Be("28");
            item.Value<string>("date").Should().Be("2018-07-09");
            item.Value<string>("DOI").Should().Be("10.3390/jsan7030028");
            item.Value<string>("extra").Should().Be("arXiv:1807.00001");
            item.Value<string>("citationKey").Should().Be("lonzettaSecurity2018");
            item["creators"].Select(c => c.Value<string>("firstName") + "|" + c.Value<string>("lastName")).Should().Equal("Angela M.|Lonzetta", "Thaier S.|Hayajneh");

            Send().Should().Be(ZoteroResult.Complete);
            _zotero.Items.Should().HaveCount(1);
        }

        [TestCase("article-journal")]
        [TestCase("review-book")]
        [TestCase("paper-conference")]
        [TestCase("article")]
        [TestCase("book")]
        [TestCase("chapter")]
        [TestCase("thesis")]
        [TestCase("report")]
        [TestCase("dataset")]
        [TestCase("software")]
        public void should_send_only_fields_that_zotero_has_for_the_type(string type)
        {
            _paper.Type = type;
            _paper.Publisher = "Fordham University";
            _paper.Url = "https://example.org";

            Send().Should().Be(ZoteroResult.Added);
            Send().Should().Be(ZoteroResult.Complete);
        }

        [TestCase("DOI", "https://doi.org/10.3390/JSAN7030028")]
        [TestCase("extra", "DOI: 10.3390/jsan7030028")]
        [TestCase("url", "https://arxiv.org/abs/1807.00001v2")]
        [TestCase("DOI", "10.48550/arXiv.1807.00001")]
        public void should_find_a_paper_by_its_ids_and_fill_only_gaps(string field, string value)
        {
            var mine = _zotero.Add("journalArticle", ("title", "My own title"), ("volume", " "), (field, value));

            Send().Should().Be(ZoteroResult.FilledIn);

            _zotero.Items.Should().HaveCount(1);
            mine.Value<string>("title").Should().Be("My own title");
            mine.Value<string>(field).Should().Be(value);
            mine.Value<string>("volume").Should().Be("7");
            mine["creators"].Should().HaveCount(2);
        }

        [TestCase("Security vulnerabilities in Bluetooth technology.", "July 2018", "", 1)]
        [TestCase("Security vulnerabilities in Bluetooth technology", "2019", "", 2)]
        [TestCase("Security vulnerabilities in Bluetooth technology", "2018", "10.1000/another", 2)]
        public void should_use_the_title_and_year_only_when_an_id_is_missing(string title, string date, string doi, int expected)
        {
            _zotero.Add("journalArticle", ("title", title), ("date", date), ("DOI", doi));

            Send();

            _zotero.Items.Should().HaveCount(expected);
        }

        [Test]
        public void should_keep_a_key_that_better_bibtex_keeps_under_extra()
        {
            var mine = _zotero.Add("journalArticle", ("DOI", _paper.Doi), ("extra", "Citation Key: mine2018"));

            Send();

            mine.Value<string>("citationKey").Should().BeEmpty();
            mine.Value<string>("extra").Should().Be("Citation Key: mine2018");
        }

        [Test]
        public void should_not_move_an_entry_but_put_a_new_one_in_the_collection()
        {
            _settings.Library = "users/123/THESIS";
            var mine = _zotero.Add("journalArticle", ("DOI", "10.3390/jsan7030028"));

            Send().Should().Be(ZoteroResult.FilledIn);
            mine["collections"].Should().BeEmpty();

            _zotero.Items.Clear();

            // The entry is gone by now, so a new one is added
            Send().Should().Be(ZoteroResult.Added);
            _zotero.Items.Values.Single()["collections"].Values<string>().Should().Equal("THESIS");
        }

        [Test]
        public void should_add_a_new_entry_when_the_old_one_is_in_the_trash()
        {
            Send();
            _zotero.Items.Values.Single()["deleted"] = 1;

            Send().Should().Be(ZoteroResult.Added);
        }

        [Test]
        public void should_read_a_large_library_once_and_then_only_its_changes()
        {
            for (var i = 0; i < 250; i++)
            {
                _zotero.Add("document", ("title", "Paper " + i), ("date", "2020"));
            }

            _zotero.Add("journalArticle", ("DOI", "10.3390/jsan7030028"));

            Send().Should().Be(ZoteroResult.FilledIn);
            _zotero.Requests.Count(r => r.EndsWith("/items/top")).Should().Be(3);

            _zotero.Requests.Clear();
            Send().Should().Be(ZoteroResult.Complete);
            _zotero.Requests.Count(r => r.EndsWith("/items/top")).Should().Be(1);
        }

        [Test]
        public void should_not_add_a_paper_that_somebody_else_adds_at_that_moment()
        {
            _zotero.Before = request =>
            {
                if (request.Method.Method == "POST" && _zotero.Items.Count == 0)
                {
                    _zotero.Add("journalArticle", ("DOI", "10.3390/jsan7030028"));
                }
            };

            Send().Should().Be(ZoteroResult.FilledIn);
            _zotero.Items.Should().HaveCount(1);
        }

        private void GivenPapers(int count)
        {
            var papers = Enumerable.Range(1, count).ToDictionary(i => i, i => new CslItem { Type = "article-journal", Title = "Paper " + i, Doi = "10.1000/" + i });

            Mocker.GetMock<ICitationExportService>().Setup(s => s.ExportByWork(It.IsAny<List<int>>())).Returns<List<int>>(ids => ids.ToDictionary(i => i, i => papers[i]));
            Mocker.GetMock<INotificationFactory>().Setup(f => f.Find(3)).Returns(new NotificationDefinition { Settings = _settings });

            // Two works that are the same paper, and one that Zotero doesn't like
            papers[2].Doi = papers[1].Doi;
            papers[3].Title = "Refuse me";
        }

        [Test]
        public void should_send_many_papers_in_few_requests_and_say_how_it_went()
        {
            GivenPapers(120);
            _zotero.Add("journalArticle", ("DOI", "10.1000/4"));
            _zotero.Add("journalArticle", ("DOI", "10.1000/6"), ("title", "Paper 6"));

            Mocker.Resolve<SendToZoteroService>().Invoking(s => s.Execute(new SendToZoteroCommand { NotificationId = 3, WorkIds = Enumerable.Range(1, 120).ToList() }))
                  .Should().Throw<CommandFailedException>().WithMessage("*see System > Log Files. 116 added, 1 filled in, 2 already complete, 1 not accepted");

            _zotero.Items.Should().HaveCount(118);
            _zotero.Requests.Count(r => r.StartsWith("POST")).Should().Be(3);
            Mocker.GetMock<INotificationStatusService>().Verify(s => s.RecordSuccess(3), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_say_how_far_it_came_when_zotero_stops_answering()
        {
            GivenPapers(120);
            _zotero.Before = _ => _settings.ApiKey = _zotero.Items.Count > 60 ? "wrong" : "good";

            Mocker.Resolve<SendToZoteroService>().Invoking(s => s.Execute(new SendToZoteroCommand { NotificationId = 3, WorkIds = Enumerable.Range(4, 117).ToList() }))
                  .Should().Throw<CommandFailedException>().WithMessage("Couldn't send all papers to Zotero: *refused*100 added*");

            Mocker.GetMock<INotificationStatusService>().Verify(s => s.RecordFailure(3, It.IsAny<TimeSpan>()), Times.Once());
        }

        [Test]
        public void should_name_the_paper_in_the_log_when_an_import_could_not_be_sent()
        {
            _settings.ApiKey = "wrong";

            Assert.Throws<ZoteroException>(() => Subject.OnReleaseImport(new WorkDownloadMessage { Work = new Work { Id = 5, Title = "Bluetooth" } }));

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_fail_when_the_connection_was_deleted()
        {
            Assert.Throws<CommandFailedException>(() => Mocker.Resolve<SendToZoteroService>().Execute(new SendToZoteroCommand { NotificationId = 9 }));
        }

        [Test]
        public void should_wait_when_zotero_asks_for_it()
        {
            _zotero.Backoff = 5;
            Send();

            _waits.Should().NotBeEmpty().And.OnlyContain(w => w > TimeSpan.Zero && w <= TimeSpan.FromSeconds(5));

            _zotero.Backoff = 600;
            Assert.Throws<ZoteroException>(() => Send()).Message.Should().Contain("asked Scholarr to wait");
        }

        [Test]
        public void should_offer_the_libraries_and_collections_the_key_may_change()
        {
            _zotero.Collections.Add(JObject.Parse("{ key: 'B', name: 'Chapter 2', parentCollection: 'A' }"));
            _zotero.Collections.Add(JObject.Parse("{ key: 'A', name: 'Thesis', parentCollection: false }"));

            _proxy.GetLibraries(_settings).Select(l => l.Value + "=" + l.Name).Should()
                  .Equal("=My Library", "users/123/A=My Library / Thesis", "users/123/B=My Library / Thesis / Chapter 2", "groups/45=Lab 45");
        }

        [Test]
        public void test_should_explain_a_wrong_key_and_one_that_may_not_write()
        {
            Subject.Test().Errors.Should().BeEmpty();

            _zotero.MayWrite = false;
            Subject.Test().Errors.Should().ContainSingle(e => e.PropertyName == "Library");

            _settings.ApiKey = "wrong";
            Subject.Test().Errors.Should().ContainSingle(e => e.PropertyName == "ApiKey");
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
