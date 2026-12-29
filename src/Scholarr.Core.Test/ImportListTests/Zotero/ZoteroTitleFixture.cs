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
    public class ZoteroTitleMatchFixture
    {
        // Authors as "first|last", or one name for an organization
        private static JObject Entry(string title, string date, params string[] authors)
        {
            var creators = authors.Select(a => a.Split('|'))
                .Select(a => a.Length == 1 ? new JObject { ["name"] = a[0] } : new JObject { ["firstName"] = a[0], ["lastName"] = a[1] });

            return new JObject { ["title"] = title, ["date"] = date, ["creators"] = new JArray(creators) };
        }

        private static WorkResource Work(params string[] authors)
        {
            return new WorkResource
            {
                Title = "Security and Privacy",
                PublicationYear = 2020,
                Authorships = authors?.Select(a => new AuthorshipResource { Author = new AuthorRefResource { DisplayName = a } }).ToList()
            };
        }

        [TestCase("Security and Privacy", "2020", "John|Smith", "John Smith")]
        [TestCase("<i>Security</i> and privacy!", "2020", "John|Smith", "John Smith")]
        [TestCase("Security and Privacy", "2020-05-01", "John|Smith", "J. Smith")]
        [TestCase("Security and Privacy", "2020", "Jürgen|Müller", "Jurgen Muller")]
        [TestCase("Security and Privacy", "2020", "Jan|van den Berg", "Jan van den Berg")]
        [TestCase("Security and Privacy", "2020", "Fordham Cyber Center", "Fordham Cyber Center")]
        public void should_match(string title, string date, string author, string found)
        {
            ZoteroTitleMatch.IsSame(Entry(title, date, author), Work(found)).Should().BeTrue();
        }

        [TestCase("Security and Privacy", "2021", "John|Smith", "John Smith")]
        [TestCase("Security and Privacy", null, "John|Smith", "John Smith")]
        [TestCase("Security and Privacy in 5G", "2020", "John|Smith", "John Smith")]
        [TestCase("Security and Privacy", "2020", "John|Smith", "Jane Doe")]
        [TestCase("Security and Privacy", "2020", "Anna|Berg", "Anna Sandberg")]
        [TestCase("Security and Privacy", "2020", "John|", "John Smith")]
        public void should_not_match(string title, string date, string author, string found)
        {
            ZoteroTitleMatch.IsSame(Entry(title, date, author), Work(found)).Should().BeFalse();
        }

        [Test]
        public void should_match_when_one_of_the_authors_does()
        {
            ZoteroTitleMatch.IsSame(Entry("Security and Privacy", "2020", "A|Alpha", "B|Beta"), Work("C Gamma", "B Beta")).Should().BeTrue();
        }

        [Test]
        public void should_not_match_without_authors()
        {
            ZoteroTitleMatch.IsSame(Entry("Security and Privacy", "2020"), Work("John Smith")).Should().BeFalse();
            ZoteroTitleMatch.IsSame(Entry("Security and Privacy", "2020", "John|Smith"), Work(null)).Should().BeFalse();
        }

        [TestCase("Security AND Privacy!", "2020", "John|Smith", "security and privacy")]
        [TestCase("Security and Privacy", null, "John|Smith", null)]
        [TestCase("Security and Privacy", "2020", "John|", null)]
        [TestCase(null, "2020", "John|Smith", null)]
        public void should_search_only_with_enough_to_compare(string title, string date, string author, string search)
        {
            ZoteroTitleMatch.SearchFor(Entry(title, date, author)).Should().Be(search);
        }
    }

    [TestFixture]
    public class ZoteroCollectionTitleFixture : CoreTest<ZoteroCollection>
    {
        private ZoteroCollectionSettings _settings;
        private List<string> _library;
        private List<string> _excluded;
        private PretendZotero _zotero;
        private List<WorkResource> _found;
        private List<ZoteroListEntry> _noted;
        private int _searches;

        [SetUp]
        public void Setup()
        {
            _settings = new ZoteroCollectionSettings { ApiKey = "good", Collection = "users/123/AAAA" };
            _library = new List<string>();
            _excluded = new List<string>();
            _zotero = new PretendZotero();
            _found = new List<WorkResource>();
            _noted = new List<ZoteroListEntry>();
            _searches = 0;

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
            Mocker.GetMock<IZoteroListEntryRepository>()
                .Setup(r => r.Upsert(It.IsAny<ZoteroListEntry>()))
                .Returns((ZoteroListEntry entry) =>
                {
                    var existing = _noted.FirstOrDefault(e => e.ImportListId == entry.ImportListId && e.Key == entry.Key);

                    if (existing != null)
                    {
                        existing.CheckedAt = entry.CheckedAt;

                        return existing;
                    }

                    _noted.Add(entry);

                    return entry;
                });

            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.GetWorksByDoi(It.IsAny<IEnumerable<string>>()))
                .Returns(new List<WorkResource>());
            Mocker.GetMock<IOpenAlexProxy>()
                .Setup(p => p.SearchWorks(It.IsAny<string>(), It.IsAny<int>()))
                .Returns((string _, int _) =>
                {
                    _searches++;

                    return _found.ToList();
                });

            Mocker.GetMock<IResearcherService>().Setup(s => s.GetAllResearchers()).Returns(new List<Researcher>());
            Mocker.GetMock<IWorkService>()
                .Setup(s => s.GetWorksForRefresh(0, It.IsAny<List<string>>()))
                .Returns((int _, List<string> ids) => ids.Intersect(_library).Select(id => new Work { ForeignWorkId = id }).ToList());
            Mocker.GetMock<IImportListExclusionService>()
                .Setup(s => s.FindByForeignId(It.IsAny<List<string>>()))
                .Returns((List<string> ids) => ids.Intersect(_excluded).Select(id => new ImportListExclusion { ForeignId = id }).ToList());

            Subject.Definition = new ImportListDefinition { Id = 1, Name = "Thesis", Settings = _settings };
        }

        private JObject GivenEntry(string title, string author)
        {
            return _zotero.Add("journalArticle", ("title", title), ("date", "2020"), ("creators", new JArray(new JObject { ["creatorType"] = "author", ["firstName"] = "A", ["lastName"] = author })), ("collections", new JArray("AAAA")));
        }

        private void GivenWork(string id, string title, string author)
        {
            _found.Add(new WorkResource
            {
                Id = "https://openalex.org/W" + id,
                Title = title,
                PublicationYear = 2020,
                Authorships = new List<AuthorshipResource>
                {
                    new AuthorshipResource { Author = new AuthorRefResource { Id = "https://openalex.org/A" + id, DisplayName = author } }
                }
            });
        }

        private List<string> Fetch() => Subject.Fetch().Select(i => i.WorkForeignId).ToList();

        [Test]
        public void should_add_the_matching_paper()
        {
            GivenEntry("Paper", "Smith");
            GivenWork("1", "Paper", "A Smith");

            Fetch().Should().Equal("W1");
        }

        [Test]
        public void should_skip_a_similar_paper_by_someone_else()
        {
            GivenEntry("Paper", "Smith");
            GivenWork("1", "Paper", "A Jones");

            Fetch().Should().BeEmpty();
        }

        [Test]
        public void should_not_search_again_at_the_next_check()
        {
            GivenEntry("Paper", "Smith");
            GivenWork("1", "Paper", "A Smith");

            Fetch();
            Fetch();

            _searches.Should().Be(1);
        }

        [Test]
        public void should_search_again_after_a_week()
        {
            GivenEntry("Paper", "Smith");
            GivenWork("1", "Paper", "A Smith");

            Fetch();

            _noted.Single().CheckedAt = DateTime.UtcNow.AddDays(-8);

            Fetch();

            _searches.Should().Be(2);
        }

        [Test]
        public void should_search_again_when_the_entry_was_changed()
        {
            var entry = GivenEntry("Paper", "Smith");

            GivenWork("1", "Paper", "A Smith");

            Fetch();

            _noted.Single().CheckedAt = DateTime.UtcNow.AddDays(-1);
            entry["dateModified"] = DateTime.UtcNow.AddHours(-1).ToString("yyyy-MM-ddTHH:mm:ssZ");

            Fetch();

            _searches.Should().Be(2);
        }

        [Test]
        public void should_leave_the_paper_out_when_the_library_has_another_version_of_it()
        {
            GivenEntry("Paper", "Smith");
            GivenWork("1", "Paper", "A Smith");
            GivenWork("2", "Paper", "A Smith");

            _library.Add("W2");

            Fetch().Should().BeEmpty();
        }

        [Test]
        public void should_not_search_for_one_without_a_year()
        {
            _zotero.Add("journalArticle", ("title", "Paper"), ("date", ""), ("creators", new JArray(new JObject { ["creatorType"] = "author", ["firstName"] = "A", ["lastName"] = "Smith" })), ("collections", new JArray("AAAA")));

            Fetch();

            _searches.Should().Be(0);
        }

        [Test]
        public void should_search_at_most_100_times_per_check()
        {
            for (var i = 0; i < 130; i++)
            {
                _zotero.Add("journalArticle", ("title", "Paper " + i), ("date", "2020"), ("creators", new JArray(new JObject { ["creatorType"] = "author", ["firstName"] = "A", ["lastName"] = "Smith" })), ("collections", new JArray("AAAA")));
            }

            Fetch();

            _searches.Should().Be(100);

            Fetch();

            _searches.Should().Be(130);
        }

        [Test]
        public void should_forget_an_entry_that_left_the_collection()
        {
            var entry = GivenEntry("Paper", "Smith");

            GivenWork("1", "Paper", "A Smith");

            Fetch();

            entry["collections"] = new JArray();

            Fetch();

            _noted.Should().BeEmpty();
        }

        [Test]
        public void should_not_search_on_first_check_and_find_entry_added_later()
        {
            _settings.AddExisting = false;

            Fetch();

            _searches.Should().Be(0);

            GivenEntry("Paper", "Smith");
            GivenWork("1", "Paper", "A Smith");

            Fetch().Should().Equal("W1");
        }
    }
}
