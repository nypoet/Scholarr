using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json.Nodes;
using Dapper;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Version-based quality (#52). PDF (ID 1) becomes "PDF (unknown version)"; Preprint (5),
    // Accepted manuscript (6) and Published version (7) PDF follow it in every profile, turned
    // off. Readarr's default "eBook" profile becomes "Papers" (the PDF ladder, cutoff Published
    // version, upgrades on) and "Spoken" becomes "Audiobook".
    [Migration(050)]
    public class version_qualities : NzbDroneMigrationBase
    {
        private static readonly int[] NewQualities = { 5, 6, 7 };

        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(UpdateProfiles);

            Execute.Sql("UPDATE \"QualityDefinitions\" SET \"Title\" = 'PDF (unknown version)' WHERE \"Quality\" = 1 AND \"Title\" = 'PDF'");
        }

        private void UpdateProfiles(IDbConnection conn, IDbTransaction tran)
        {
            var profiles = conn.Query<(int Id, string Name, int Cutoff, bool? UpgradeAllowed, string Items)>(
                "SELECT \"Id\", \"Name\", \"Cutoff\", \"UpgradeAllowed\", \"Items\" FROM \"QualityProfiles\"", transaction: tran).ToList();
            var names = profiles.Select(p => p.Name).ToHashSet();

            foreach (var profile in profiles)
            {
                var items = JsonNode.Parse(profile.Items).AsArray();
                var name = profile.Name;
                var cutoff = profile.Cutoff;
                var upgradeAllowed = profile.UpgradeAllowed;

                AddLadder(items);

                if (name == "eBook" && !names.Contains("Papers"))
                {
                    name = "Papers";
                    cutoff = 7;
                    upgradeAllowed = true;

                    foreach (var item in items)
                    {
                        item["allowed"] = Qualities(item).All(q => q == 1 || NewQualities.Contains(q));
                    }
                }
                else if (name == "Spoken" && !names.Contains("Audiobook"))
                {
                    name = "Audiobook";
                }

                conn.Execute("UPDATE \"QualityProfiles\" SET \"Name\" = @Name, \"Cutoff\" = @Cutoff, \"UpgradeAllowed\" = @UpgradeAllowed, \"Items\" = @Items WHERE \"Id\" = @Id",
                    new { Id = profile.Id, Name = name, Cutoff = cutoff, UpgradeAllowed = upgradeAllowed, Items = items.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }) },
                    transaction: tran);
            }
        }

        // Puts the new qualities right after the item holding PDF, lowest first
        private static void AddLadder(JsonArray items)
        {
            if (items.SelectMany(Qualities).Any(q => NewQualities.Contains(q)))
            {
                return;
            }

            var pdf = items.ToList().FindIndex(item => Qualities(item).Contains(1));
            var at = pdf < 0 ? items.Count : pdf + 1;

            foreach (var quality in NewQualities.Reverse())
            {
                items.Insert(at, new JsonObject
                {
                    ["quality"] = quality,
                    ["items"] = new JsonArray(),
                    ["allowed"] = false
                });
            }
        }

        private static IEnumerable<int> Qualities(JsonNode item)
        {
            if (item?["quality"] is JsonValue value && value.TryGetValue<int>(out var quality))
            {
                yield return quality;
            }

            foreach (var child in item?["items"]?.AsArray() ?? new JsonArray())
            {
                foreach (var inner in Qualities(child))
                {
                    yield return inner;
                }
            }
        }
    }
}
