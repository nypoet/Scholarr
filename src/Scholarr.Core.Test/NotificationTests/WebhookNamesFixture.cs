using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Http;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.Download;
using Scholarr.Core.HealthCheck;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Notifications;
using Scholarr.Core.Notifications.Webhook;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.NotificationTests
{
    // The names a webhook sends (#129), and docs/wiki/Webhooks.md, which lists them
    [TestFixture]
    public class WebhookNamesFixture : CoreTest<WebhookProxy>
    {
        private static readonly Regex OldWord = new ("author|book|edition", RegexOptions.IgnoreCase);

        private List<string> _sent;

        [SetUp]
        public void Setup()
        {
            _sent = new List<string>();
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.InstanceName).Returns("Scholarr");
            Mocker.GetMock<IHttpClient>()
                .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                .Callback<HttpRequest>(r => _sent.Add(Encoding.UTF8.GetString(r.ContentData)));
        }

        // One message of every kind
        private List<JsonElement> SendAll(WebhookNames names)
        {
            var webhook = new Webhook(Subject, Mocker.Resolve<IConfigFileProvider>())
            {
                Definition = new NotificationDefinition { Settings = new WebhookSettings { Url = "http://example.org", Names = (int)names } }
            };

            var researcher = new Researcher { Id = 3, Path = "/papers", Metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh", ForeignResearcherId = "A5059809226" } };
            var work = new Work
            {
                Id = 801,
                Title = "The book of authors",
                ForeignWorkId = "W2782522152",
                ReleaseDate = new DateTime(2018, 7, 19),
                Researcher = researcher,
                Versions = new List<WorkVersion> { new () { Monitored = true, Title = "The book of authors", ForeignVersionId = "W2782522152:S1", Asin = "A", Isbn13 = "I" } }
            };
            var quality = new QualityModel(Quality.PublishedPDF);
            var file = new WorkFile { Id = 1, Path = "/papers/author.pdf", Quality = quality, ReleaseGroup = "G", SceneName = "S", Size = 5, DateAdded = DateTime.UtcNow };
            var client = new DownloadClientItemClientInfo { Name = "Direct", Type = "Direct" };

            webhook.OnGrab(new GrabMessage
            {
                Researcher = researcher,
                Quality = quality,
                DownloadClientName = "Direct",
                DownloadClientType = "Direct",
                DownloadId = "1",
                RemoteWork = new RemoteWork
                {
                    Works = new List<Work> { work },
                    ParsedWorkInfo = new ParsedWorkInfo { ReleaseGroup = "G" },
                    Release = new ReleaseInfo { Title = "T", Indexer = "Open Access", Size = 5 },
                    CustomFormats = new List<CustomFormat>()
                }
            });
            webhook.OnReleaseImport(new WorkDownloadMessage { Researcher = researcher, Work = work, WorkFiles = new List<WorkFile> { file }, OldFiles = new List<WorkFile> { file }, DownloadClientInfo = client, DownloadId = "1" });
            webhook.OnRename(researcher, new List<RenamedWorkFile> { new () { WorkFile = file, PreviousPath = "/old" } });
            webhook.OnResearcherAdded(researcher);
            webhook.OnResearcherDelete(new ResearcherDeleteMessage(researcher, true));
            webhook.OnWorkDelete(new WorkDeleteMessage(work, true));
            webhook.OnWorkFileDelete(new WorkFileDeleteMessage { Work = work, WorkFile = file });
            webhook.OnHealthIssue(new Core.HealthCheck.HealthCheck(GetType(), HealthCheckResult.Warning, "A message", "#x"));
            webhook.OnApplicationUpdate(new ApplicationUpdateMessage { Message = "M", PreviousVersion = new Version(1, 0), NewVersion = new Version(1, 1) });
            webhook.Test();

            _sent.Should().HaveCount(Enum.GetValues<WebhookEventType>().Length);

            return _sent.Select(s => JsonDocument.Parse(s).RootElement).ToList();
        }

        private static IEnumerable<string> Names(JsonElement json)
        {
            return json.ValueKind switch
            {
                JsonValueKind.Object => json.EnumerateObject().SelectMany(p => Names(p.Value).Prepend(p.Name)),
                JsonValueKind.Array => json.EnumerateArray().SelectMany(Names),
                _ => Enumerable.Empty<string>()
            };
        }

        private static IEnumerable<string> Events(IEnumerable<JsonElement> messages)
        {
            return messages.Select(m => m.GetProperty("eventType").GetString());
        }

        [Test]
        public void new_webhooks_should_send_scholarr_names()
        {
            new WebhookSettings().Names.Should().Be((int)WebhookNames.Scholarr);

            var messages = SendAll(WebhookNames.Scholarr);

            messages.SelectMany(Names).Concat(Events(messages)).Where(n => OldWord.IsMatch(n)).Should().BeEmpty();
            Events(messages).Should().Contain(new[] { "ResearcherAdded", "ResearcherDelete", "WorkDelete", "WorkFileDelete" });

            // Text is not a name
            messages[0].GetProperty("works")[0].GetProperty("title").GetString().Should().Be("The book of authors");
            messages[0].GetProperty("works")[0].GetProperty("workVersion").GetProperty("isbn13").GetString().Should().Be("I");
        }

        [Test]
        public void readarr_names_should_stay_as_they_were()
        {
            var messages = SendAll(WebhookNames.Readarr);

            Events(messages).Should().Equal("Grab", "Download", "Rename", "AuthorAdded", "AuthorDelete", "BookDelete", "BookFileDelete", "Health", "ApplicationUpdate", "Test");
            messages[0].EnumerateObject().Select(p => p.Name).Should().Equal("author", "books", "release", "downloadClient", "downloadClientType", "downloadId", "eventType", "instanceName");
            messages[1].EnumerateObject().Select(p => p.Name).Should().Contain(new[] { "author", "book", "bookFiles", "deletedFiles" });
            messages.SelectMany(Names).Where(n => Regex.IsMatch(n, "researcher|work", RegexOptions.IgnoreCase)).Should().BeEmpty();
        }

        [TestCase(WebhookNames.Scholarr)]
        [TestCase(WebhookNames.Readarr)]
        public void the_wiki_should_name_every_event_and_field(WebhookNames names)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "docs", "wiki", "Webhooks.md")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("docs/wiki/Webhooks.md not found next to the test binaries");
            }

            var doc = File.ReadAllText(Path.Combine(dir.FullName, "docs", "wiki", "Webhooks.md"));
            var messages = SendAll(names);

            messages.SelectMany(Names).Concat(Events(messages)).Distinct().Where(n => !doc.Contains($"`{n}`")).Should().BeEmpty();
        }
    }
}
