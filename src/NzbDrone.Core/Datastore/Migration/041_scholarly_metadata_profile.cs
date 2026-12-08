using System.Data;
using System.Linq;
using Dapper;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Readarr's metadata profiles filter on Goodreads-style popularity (rating x votes). Works from
    // OpenAlex have no ratings, so any minimum above 0 hides every work. Untouched "Standard"
    // profiles get Scholarr's defaults; any other popularity minimum is reset to 0. The "None"
    // profile is left alone: Readarr marks it with an impossible popularity of 1e10.
    [Migration(041)]
    public class scholarly_metadata_profile : NzbDroneMigrationBase
    {
        private const double NonePopularity = 1e10;

        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(UpdateProfiles);
        }

        private void UpdateProfiles(IDbConnection conn, IDbTransaction tran)
        {
            var profiles = conn.Query<Profile041>(
                "SELECT \"Id\", \"Name\", \"MinPopularity\", \"SkipMissingDate\", \"SkipMissingIsbn\", \"SkipPartsAndSets\", " +
                "\"SkipSeriesSecondary\", \"AllowedLanguages\", \"MinPages\", \"Ignored\" FROM \"MetadataProfiles\"",
                transaction: tran).ToList();

            foreach (var profile in profiles.Where(p => p.MinPopularity != NonePopularity))
            {
                if (IsReadarrStandard(profile))
                {
                    _logger.Info("Updating metadata profile '{0}' to Scholarr's defaults: no popularity minimum, all languages, parts and sets kept", profile.Name);

                    conn.Execute(
                        "UPDATE \"MetadataProfiles\" SET \"MinPopularity\" = 0, \"SkipPartsAndSets\" = @False, \"AllowedLanguages\" = '' WHERE \"Id\" = @Id",
                        new { profile.Id, False = false },
                        transaction: tran);
                }
                else if (profile.MinPopularity > 0)
                {
                    _logger.Info("Metadata profile '{0}': removing popularity minimum {1}, which works from OpenAlex can never meet", profile.Name, profile.MinPopularity);

                    conn.Execute("UPDATE \"MetadataProfiles\" SET \"MinPopularity\" = 0 WHERE \"Id\" = @Id", new { profile.Id }, transaction: tran);
                }
            }
        }

        private static bool IsReadarrStandard(Profile041 p)
        {
            return p.Name == "Standard" &&
                   p.MinPopularity == 350 &&
                   p.SkipMissingDate &&
                   !p.SkipMissingIsbn &&
                   p.SkipPartsAndSets &&
                   !p.SkipSeriesSecondary &&
                   p.AllowedLanguages == "eng, null" &&
                   p.MinPages == 0 &&
                   (string.IsNullOrWhiteSpace(p.Ignored) || p.Ignored.Trim() == "[]");
        }

        private class Profile041
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public double MinPopularity { get; set; }
            public bool SkipMissingDate { get; set; }
            public bool SkipMissingIsbn { get; set; }
            public bool SkipPartsAndSets { get; set; }
            public bool SkipSeriesSecondary { get; set; }
            public string AllowedLanguages { get; set; }
            public int MinPages { get; set; }
            public string Ignored { get; set; }
        }
    }
}
