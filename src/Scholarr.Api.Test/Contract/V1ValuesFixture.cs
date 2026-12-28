using System.ComponentModel;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Api.V1.Commands;
using Scholarr.Common.Serializer;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.History;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Api.Test.Contract
{
    // The code has Scholarr's names; /api/v1 still sends and takes Readarr's
    [TestFixture]
    public class V1ValuesFixture
    {
        [TestCase(EntityHistoryEventType.WorkFileImported, "bookFileImported")]
        [TestCase(EntityHistoryEventType.WorkImportIncomplete, "bookImportIncomplete")]
        [TestCase(EntityHistoryEventType.Grabbed, "grabbed")]
        public void values_should_have_their_old_names(EntityHistoryEventType value, string sent)
        {
            STJson.ToJson(new { value }).Should().Contain($"\"{sent}\"");
        }

        [TestCase("\"bookReleaseDate\"")]
        [TestCase("\"BookReleaseDate\"")]
        [TestCase("\"workReleaseDate\"")]
        [TestCase("1")]
        public void should_read_a_value_by_its_old_name_its_new_name_or_its_number(string sent)
        {
            STJson.Deserialize(sent, typeof(FileDateType)).Should().Be(FileDateType.WorkReleaseDate);
        }

        [TestCase("bookFileImported")]
        [TestCase("workFileImported")]
        [TestCase("3")]
        public void an_address_should_take_a_value_by_any_of_its_names(string sent)
        {
            TypeDescriptor.GetConverter(typeof(EntityHistoryEventType)).ConvertFromInvariantString(sent).Should().Be(EntityHistoryEventType.WorkFileImported);
        }

        [Test]
        public void a_command_should_have_its_old_name_everywhere()
        {
            var body = new RefreshResearcherCommand(3);
            var resource = new CommandModel { Name = body.Name, Body = body }.ToResource();
            var json = STJson.ToJson(resource);

            resource.Name.Should().Be("RefreshAuthor");
            resource.CommandName.Should().Be("Refresh Researcher");
            json.Should().Contain("\"authorId\": 3").And.NotContain("RefreshResearcher");
        }
    }
}
