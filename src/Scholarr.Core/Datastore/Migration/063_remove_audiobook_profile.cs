using System.Data;
using System.Linq;
using System.Text.Json.Nodes;
using Dapper;
using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Scholarr used to add an "Audiobook" quality profile (#124). It goes if nothing uses it and
    // nobody changed it. It also stays if it is the only profile left.
    [Migration(171)]
    public class remove_audiobook_profile : ScholarrMigrationBase
    {
        private const int Mp3 = 10;

        // As Scholarr made it: every quality in this order, and only the audio ones ticked
        private static readonly int[] Qualities = { 0, 1, 5, 6, 7, 2, 3, 4, 13, 10, 12, 11 };
        private static readonly int[] Ticked = { 13, 10, 12, 11 };

        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(RemoveProfile);
        }

        private void RemoveProfile(IDbConnection conn, IDbTransaction tran)
        {
            var profiles = conn.Query<Profile>("SELECT * FROM \"QualityProfiles\"", transaction: tran).ToList();
            var audiobook = profiles.FirstOrDefault(p => p.Name == "Audiobook");

            if (audiobook == null || profiles.Count == 1 || !IsUnchanged(audiobook))
            {
                return;
            }

            var uses = conn.ExecuteScalar<int>("SELECT (SELECT COUNT(*) FROM \"Authors\" WHERE \"QualityProfileId\" = @Id) + " +
                                               "(SELECT COUNT(*) FROM \"ImportLists\" WHERE \"ProfileId\" = @Id) + " +
                                               "(SELECT COUNT(*) FROM \"RootFolders\" WHERE \"DefaultQualityProfileId\" = @Id)",
                new { audiobook.Id },
                tran);

            if (uses == 0)
            {
                conn.Execute("DELETE FROM \"QualityProfiles\" WHERE \"Id\" = @Id", new { audiobook.Id }, tran);
            }
        }

        private static bool IsUnchanged(Profile profile)
        {
            var items = JsonNode.Parse(profile.Items).AsArray();

            // A group has no quality of its own
            return profile.Cutoff == Mp3 &&
                   profile.UpgradeAllowed != true &&
                   (profile.MinFormatScore ?? 0) == 0 &&
                   (profile.CutoffFormatScore ?? 0) == 0 &&
                   items.Select(i => (int?)i["quality"] ?? -1).SequenceEqual(Qualities) &&
                   items.Where(i => (bool)i["allowed"]).Select(i => (int)i["quality"]).SequenceEqual(Ticked) &&
                   JsonNode.Parse(profile.FormatItems ?? "[]").AsArray().All(f => ((int?)f["score"] ?? 0) == 0);
        }

        private class Profile
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public int Cutoff { get; set; }
            public bool? UpgradeAllowed { get; set; }
            public string Items { get; set; }
            public string FormatItems { get; set; }
            public int? MinFormatScore { get; set; }
            public int? CutoffFormatScore { get; set; }
        }
    }
}
