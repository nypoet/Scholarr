using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class profile_years_and_citationsFixture : MigrationTest<profile_years_and_citations>
    {
        private static object Profile(string name, double minPopularity) => new
        {
            Name = name,
            MinPopularity = minPopularity,
            SkipMissingDate = true,
            SkipMissingIsbn = true,
            SkipPartsAndSets = true,
            SkipSeriesSecondary = true,
            AllowedLanguages = "",
            MinPages = 0,
            Ignored = "[]",
            SkipWorkTypes = "[]"
        };

        [Test]
        public void should_switch_off_book_options_and_add_year_and_citation_limits()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("MetadataProfiles").Row(Profile("Standard", 350));
                c.Insert.IntoTable("MetadataProfiles").Row(Profile("None", 1e10));
            });

            var profiles = db.Query<Profile48>("SELECT \"Name\", \"MinPopularity\", \"SkipMissingIsbn\", \"SkipPartsAndSets\", \"SkipSeriesSecondary\", \"MinYear\", \"MaxYear\", \"MinCitations\", \"CitationGraceYears\" FROM \"MetadataProfiles\"").ToDictionary(p => p.Name);

            foreach (var profile in profiles.Values)
            {
                profile.SkipMissingIsbn.Should().BeFalse();
                profile.SkipPartsAndSets.Should().BeFalse();
                profile.SkipSeriesSecondary.Should().BeFalse();
                profile.MinYear.Should().BeNull();
                profile.MaxYear.Should().BeNull();
                profile.MinCitations.Should().Be(0);
                profile.CitationGraceYears.Should().Be(2);
            }

            profiles["Standard"].MinPopularity.Should().Be(0);
            profiles["None"].MinPopularity.Should().Be(1e10);
        }

        private class Profile48
        {
            public string Name { get; set; }
            public double MinPopularity { get; set; }
            public bool SkipMissingIsbn { get; set; }
            public bool SkipPartsAndSets { get; set; }
            public bool SkipSeriesSecondary { get; set; }
            public int? MinYear { get; set; }
            public int? MaxYear { get; set; }
            public int MinCitations { get; set; }
            public int CitationGraceYears { get; set; }
        }
    }
}
