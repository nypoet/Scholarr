using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class custom_filter_namesFixture : MigrationTest<custom_filter_names>
    {
        [TestCase("bookIndex", "author", "workIndex", "researcher")]
        [TestCase("authorIndex", "bookProgress", "researcherIndex", "workProgress")]
        [TestCase("bookshelf", "status", "monitoring", "status")]
        [TestCase("releases", "title", "releases", "title")]
        public void saved_filters_should_follow_the_pages(string type, string key, string newType, string newKey)
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("CustomFilters").Row(new
            {
                Type = type,
                Label = "My book filter",
                Filters = "[{\"key\":\"" + key + "\",\"value\":[\"book\"],\"type\":\"contains\"}]"
            }));

            var filter = db.Query<CustomFilter173>("SELECT \"Type\", \"Label\", \"Filters\" FROM \"CustomFilters\"").Single();

            filter.Type.Should().Be(newType);
            filter.Label.Should().Be("My book filter");
            filter.Filters.Should().Be("[{\"key\":\"" + newKey + "\",\"value\":[\"book\"],\"type\":\"contains\"}]");
        }

        private class CustomFilter173
        {
            public string Type { get; set; }
            public string Label { get; set; }
            public string Filters { get; set; }
        }
    }
}
