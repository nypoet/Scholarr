using System;
using System.Linq;
using System.Text.Json.Nodes;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.ApiNames;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class saved_namesFixture : MigrationTest<saved_names>
    {
        [Test]
        public void every_job_should_keep_its_history_and_schedule()
        {
            var names = V1Names.Commands.Keys.Append("RssSync").ToList();

            var db = WithMigrationTestDb(m =>
            {
                foreach (var name in names)
                {
                    m.Insert.IntoTable("Commands").Row(new { Name = name, Body = "{}", Priority = 0, Status = 2, QueuedAt = DateTime.UtcNow, Trigger = 0, Result = 1 });
                    m.Insert.IntoTable("ScheduledTasks").Row(new { TypeName = $"Scholarr.Core.Books.Commands.{name}Command", Interval = 720, LastExecution = DateTime.UtcNow });
                }
            });

            var expected = V1Names.Commands.Values.Append("RssSync").ToList();

            db.Query("SELECT \"Name\" FROM \"Commands\" ORDER BY \"Id\"").Select(r => r["Name"].ToString()).Should().Equal(expected);
            db.Query("SELECT \"TypeName\" FROM \"ScheduledTasks\" ORDER BY \"Id\"").Select(r => r["TypeName"].ToString()).Should().Equal(expected.Select(n => $"Scholarr.Core.Books.Commands.{n}Command"));

            // These are real jobs
            var types = typeof(Command).Assembly.GetTypes().Select(t => t.Name).ToList();
            types.Should().Contain(expected.Select(n => n + "Command"));
        }

        [Test]
        public void should_keep_the_settings()
        {
            var db = WithMigrationTestDb(m =>
            {
                m.Insert.IntoTable("Config").Row(new { Key = "autounmonitorpreviouslydownloadedbooks", Value = "True" });
                m.Insert.IntoTable("Config").Row(new { Key = "filedate", Value = "BookReleaseDate" });
                m.Insert.IntoTable("Config").Row(new { Key = "recyclebin", Value = "/BookReleaseDate" });
            });

            db.Query("SELECT \"Key\", \"Value\" FROM \"Config\" ORDER BY \"Id\"").Select(r => r["Key"] + "=" + r["Value"])
              .Should().Equal("autounmonitorpreviouslydownloadedworks=True", "filedate=WorkReleaseDate", "recyclebin=/BookReleaseDate");
        }

        [Test]
        public void should_rename_the_fields_of_a_release_and_nothing_else()
        {
            var db = WithMigrationTestDb(m =>
            {
                foreach (var release in new[] { "{\"title\": \"The author and the book\", \"author\": \"Thaier Hayajneh\", \"book\": \"A Paper\", \"foreignBookId\": \"W1\", \"size\": 5}", "{\"title\": \"author\"}", "broken" })
                {
                    m.Insert.IntoTable("DownloadHistory").Row(new { EventType = 1, ResearcherId = 3, DownloadId = "a", SourceTitle = "A Paper", Release = release });
                }
            });

            var releases = db.Query("SELECT \"Release\" FROM \"DownloadHistory\" ORDER BY \"Id\"").Select(r => r["Release"].ToString()).ToList();

            JsonNode.Parse(releases[0]).AsObject().Select(p => p.Key + "=" + p.Value).Should().BeEquivalentTo("title=The author and the book", "researcher=Thaier Hayajneh", "work=A Paper", "foreignWorkId=W1", "size=5");
            releases.Skip(1).Should().Equal("{\"title\": \"author\"}", "broken");
        }
    }
}
