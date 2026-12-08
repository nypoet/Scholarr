using System.Linq;
using FluentAssertions;
using Newtonsoft.Json;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class work_typeFixture : MigrationTest<work_type>
    {
        private static object Profile(string name, double minPopularity) => new
        {
            Name = name,
            MinPopularity = minPopularity,
            SkipMissingDate = true,
            SkipMissingIsbn = false,
            SkipPartsAndSets = false,
            SkipSeriesSecondary = false,
            AllowedLanguages = string.Empty,
            MinPages = 0,
            Ignored = "[]"
        };

        [Test]
        public void should_give_every_profile_but_none_the_default_skip_list()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("MetadataProfiles").Row(Profile("Standard", 0));
                c.Insert.IntoTable("MetadataProfiles").Row(Profile("Mine", 0));
                c.Insert.IntoTable("MetadataProfiles").Row(Profile("None", 1e10));
            });

            var profiles = db.Query<Profile42>("SELECT \"Name\", \"SkipWorkTypes\" FROM \"MetadataProfiles\"").ToDictionary(p => p.Name, p => JsonConvert.DeserializeObject<string[]>(p.SkipWorkTypes));

            profiles["Standard"].Should().Contain("erratum").And.Contain("paratext").And.NotContain("article");
            profiles["Mine"].Should().Equal(profiles["Standard"]);
            profiles["None"].Should().BeEmpty();
        }

        [Test]
        public void should_add_an_empty_work_type_to_existing_books()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("Books").Row(new
            {
                AuthorMetadataId = 1,
                ForeignBookId = "W1",
                TitleSlug = "W1",
                Title = "A work",
                CleanTitle = "awork",
                Monitored = true,
                AnyEditionOk = true,
                Added = System.DateTime.UtcNow,
                Links = "[]",
                Genres = "[]",
                RelatedBooks = "[]",
                Ratings = "{}"
            }));

            db.Query<Book42>("SELECT \"Title\", \"WorkType\" FROM \"Books\"").Single().WorkType.Should().BeNull();
        }

        private class Profile42
        {
            public string Name { get; set; }
            public string SkipWorkTypes { get; set; }
        }

        private class Book42
        {
            public string Title { get; set; }
            public string WorkType { get; set; }
        }
    }
}
