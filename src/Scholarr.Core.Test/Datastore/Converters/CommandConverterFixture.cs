using System.Data.SQLite;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Datastore.Converters;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Converters
{
    [TestFixture]
    public class CommandConverterFixture : CoreTest<CommandConverter>
    {
        private SQLiteParameter _param;

        [SetUp]
        public void Setup()
        {
            _param = new SQLiteParameter();
        }

        [Test]
        public void should_return_json_string_when_saving_boolean_to_db()
        {
            var command = new RefreshResearcherCommand();

            Subject.SetValue(_param, command);
            _param.Value.Should().BeOfType<string>();
        }

        [Test]
        public void should_return_null_for_null_value_when_saving_to_db()
        {
            Subject.SetValue(_param, null);
            _param.Value.Should().BeNull();
        }

        [Test]
        public void should_return_command_when_getting_json_from_db()
        {
            var data = "{\"name\": \"RefreshAuthor\"}";

            Subject.Parse(data).Should().BeOfType<RefreshResearcherCommand>();
        }

        [Test]
        public void a_saved_command_should_come_back_the_same()
        {
            Subject.SetValue(_param, new RefreshResearcherCommand(3, true));

            var command = Subject.Parse(_param.Value).Should().BeOfType<RefreshResearcherCommand>().Subject;
            command.Name.Should().Be("RefreshResearcher");
            command.ResearcherId.Should().Be(3);
            command.IsNewResearcher.Should().BeTrue();
        }

        [Test]
        public void should_return_unknown_command_when_getting_json_from_db()
        {
            var data = "{\"name\": \"EnsureMediaCovers\"}";

            Subject.Parse(data).Should().BeOfType<UnknownCommand>();
        }

        [Test]
        public void should_return_null_for_null_value_when_getting_from_db()
        {
            Subject.Parse(null).Should().BeNull();
        }
    }
}
