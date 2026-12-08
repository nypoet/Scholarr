using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class scholarly_metadata_profileFixture : MigrationTest<scholarly_metadata_profile>
    {
        private static object ReadarrStandard(string name = "Standard", double minPopularity = 350, string allowedLanguages = "eng, null", string ignored = "[]") => new
        {
            Name = name,
            MinPopularity = minPopularity,
            SkipMissingDate = true,
            SkipMissingIsbn = false,
            SkipPartsAndSets = true,
            SkipSeriesSecondary = false,
            AllowedLanguages = allowedLanguages,
            MinPages = 0,
            Ignored = ignored
        };

        private static Profile41 Get(System.Collections.Generic.IEnumerable<Profile41> profiles, string name) => profiles.Single(p => p.Name == name);

        [Test]
        public void should_give_untouched_standard_profile_scholarly_defaults()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("MetadataProfiles").Row(ReadarrStandard()));

            var standard = Get(db.Query<Profile41>("SELECT \"Name\", \"MinPopularity\", \"SkipMissingDate\", \"SkipPartsAndSets\", \"AllowedLanguages\", \"Ignored\" FROM \"MetadataProfiles\""), "Standard");

            standard.MinPopularity.Should().Be(0);
            standard.SkipPartsAndSets.Should().BeFalse();
            standard.AllowedLanguages.Should().BeEmpty();
            standard.SkipMissingDate.Should().BeTrue();
        }

        [Test]
        public void customised_profiles_should_only_lose_their_popularity_minimum()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("MetadataProfiles").Row(ReadarrStandard(allowedLanguages: "eng, fre"));
                c.Insert.IntoTable("MetadataProfiles").Row(ReadarrStandard(name: "Mine", minPopularity: 50, ignored: "[\"erratum\"]"));
            });

            var profiles = db.Query<Profile41>("SELECT \"Name\", \"MinPopularity\", \"SkipMissingDate\", \"SkipPartsAndSets\", \"AllowedLanguages\", \"Ignored\" FROM \"MetadataProfiles\"").ToList();

            foreach (var profile in profiles)
            {
                profile.MinPopularity.Should().Be(0);
                profile.SkipPartsAndSets.Should().BeTrue();
            }

            Get(profiles, "Standard").AllowedLanguages.Should().Be("eng, fre");
            Get(profiles, "Mine").AllowedLanguages.Should().Be("eng, null");
            Get(profiles, "Mine").Ignored.Should().Be("[\"erratum\"]");
        }

        [Test]
        public void should_leave_the_none_profile_alone()
        {
            var db = WithMigrationTestDb(c => c.Insert.IntoTable("MetadataProfiles").Row(ReadarrStandard(name: "None", minPopularity: 1e10)));

            Get(db.Query<Profile41>("SELECT \"Name\", \"MinPopularity\", \"SkipMissingDate\", \"SkipPartsAndSets\", \"AllowedLanguages\", \"Ignored\" FROM \"MetadataProfiles\""), "None").MinPopularity.Should().Be(1e10);
        }

        private class Profile41
        {
            public string Name { get; set; }
            public double MinPopularity { get; set; }
            public bool SkipMissingDate { get; set; }
            public bool SkipPartsAndSets { get; set; }
            public string AllowedLanguages { get; set; }
            public string Ignored { get; set; }
        }
    }
}
