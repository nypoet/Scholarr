using System;
using System.Linq;
using System.Text.Json.Nodes;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class unknown_preprint_versionFixture : MigrationTest<unknown_preprint_version>
    {
        private static string Quality(int quality, int version)
        {
            return $"{{\"quality\": {quality}, \"revision\": {{\"version\": {version}, \"real\": 0, \"isRepack\": false}}}}";
        }

        [Test]
        public void preprints_without_an_arxiv_version_should_have_no_version()
        {
            var db = WithMigrationTestDb(c =>
            {
                foreach (var (title, quality, version) in new[]
                {
                    ("Hayajneh - Biometric Authentication (2018) [Preprint, www.preprints.org] PDF", 5, 1),
                    ("Tao - Mathematical exploration [arXiv 2511.02864v1, arxiv.org] PDF", 5, 1),
                    ("Tao - Mathematical exploration [arXiv 2511.02864v2, arxiv.org] PDF", 5, 2),
                    ("Hayajneh - DeepImageDroid (2024) [Published Version, ieeexplore.ieee.org] PDF", 7, 1)
                })
                {
                    c.Insert.IntoTable("History").Row(new
                    {
                        SourceTitle = title,
                        Date = DateTime.UtcNow,
                        Quality = Quality(quality, version),
                        Data = "{}",
                        EventType = 1,
                        AuthorId = 1,
                        BookId = 1
                    });
                }

                c.Insert.IntoTable("BookFiles").Row(new
                {
                    EditionId = 1,
                    Quality = Quality(5, 1),
                    Size = 1000,
                    DateAdded = DateTime.UtcNow,
                    Part = 1,
                    IndexerFlags = 0,
                    Path = "/papers/Hayajneh/Biometric Authentication (2018) - Preprint.pdf"
                });

                c.Insert.IntoTable("PendingReleases").Row(new
                {
                    Title = "Hayajneh - Biometric Authentication (2018) [Preprint, www.preprints.org] PDF",
                    Added = DateTime.UtcNow,
                    Release = "{\"title\": \"Hayajneh - Biometric Authentication (2018) [Preprint, www.preprints.org] PDF\"}",
                    AuthorId = 1,
                    ParsedBookInfo = "{\"bookTitle\": \"Biometric Authentication\", \"quality\": " + Quality(5, 1) + "}",
                    Reason = 0
                });
            });

            db.Query<Row163>("SELECT \"Quality\" AS \"Json\" FROM \"History\" ORDER BY \"Id\"").Select(r => Version(r.Json))
                .Should().Equal(0, 1, 2, 1);
            Version(db.Query<Row163>("SELECT \"Quality\" AS \"Json\" FROM \"BookFiles\"").Single().Json).Should().Be(0);

            var parsed = JsonNode.Parse(db.Query<Row163>("SELECT \"ParsedBookInfo\" AS \"Json\" FROM \"PendingReleases\"").Single().Json);
            parsed["quality"]["revision"]["version"].GetValue<int>().Should().Be(0);
            parsed["bookTitle"].GetValue<string>().Should().Be("Biometric Authentication");
        }

        private static int Version(string json)
        {
            return JsonNode.Parse(json)["revision"]["version"].GetValue<int>();
        }

        private class Row163
        {
            public string Json { get; set; }
        }
    }
}
