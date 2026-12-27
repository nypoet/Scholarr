using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Api.V1.BookFiles;
using Scholarr.Core.Datastore.Events;
using Scholarr.Http;
using Scholarr.SignalR;

namespace Scholarr.Api.Test.SignalR
{
    // Live updates for the web pages have the names of /api/v2 (#130)
    [TestFixture]
    public class MessageNamesFixture
    {
        private static SignalRMessage Send(string name, object body)
        {
            return SignalRMessageBroadcaster.ToV2(new SignalRMessage { Name = name, Body = body, Action = ModelAction.Updated });
        }

        [TestCase("author", "researcher")]
        [TestCase("book", "work")]
        [TestCase("bookfile", "workfile")]
        [TestCase("wanted/missing", "wanted/missing")]
        [TestCase("queue", "queue")]
        public void message_should_have_the_v2_name(string name, string expected)
        {
            Send(name, new { }).Name.Should().Be(expected);
        }

        [Test]
        public void resource_should_have_v2_fields()
        {
            var file = new BookFileResource { Id = 7, AuthorId = 3, BookId = 801 };
            var body = (JsonElement)Send("bookfile", new ResourceChangeMessage<BookFileResource>(file, ModelAction.Updated)).Body;

            body.GetProperty("action").GetString().Should().Be("updated");
            body.GetProperty("resource").GetProperty("researcherId").GetInt32().Should().Be(3);
            body.GetProperty("resource").GetProperty("workId").GetInt32().Should().Be(801);
            body.GetProperty("resource").TryGetProperty("authorId", out _).Should().BeFalse();
        }

        [TestCase("command", "RefreshResearcher")]
        [TestCase("tag", "RefreshAuthor")]
        public void only_commands_should_have_command_names_changed(string message, string expected)
        {
            var body = (JsonElement)Send(message, new { Resource = new { Name = "RefreshAuthor" } }).Body;

            body.GetProperty("resource").GetProperty("name").GetString().Should().Be(expected);
        }
    }
}
