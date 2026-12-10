using System.Data;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Dapper;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // A preprint's revision is its arXiv version; one without (preprints.org, Research Square, SSRN)
    // was saved as v1 and is now 0, "version unknown" (#70). Preprint PDF (quality 5) entries whose
    // names hold no arXiv ID with a version are changed; the others keep their version.
    [Migration(163)]
    public class unknown_preprint_version : NzbDroneMigrationBase
    {
        private const int PreprintPdf = 5;

        // As QualityParser's, at the time of this migration
        private static readonly Regex ArxivVersion = new (@"(?:\b|_)(?:\d{4}\.\d{4,5}|[a-z\-]+(?:\.[a-z]{2})?[/_]\d{7})v(?<version>\d{1,3})(?:\b|_)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(UpdateQualities);
        }

        private void UpdateQualities(IDbConnection conn, IDbTransaction tran)
        {
            UpdateTable(conn, tran, "BookFiles", "Quality", "\"Path\", \"SceneName\", \"OriginalFilePath\"", null);
            UpdateTable(conn, tran, "History", "Quality", "\"SourceTitle\"", null);
            UpdateTable(conn, tran, "Blocklist", "Quality", "\"SourceTitle\"", null);
            UpdateTable(conn, tran, "PendingReleases", "ParsedBookInfo", "\"Release\"", "quality");
        }

        // Rows are read whole so the names can be checked with the same pattern as the parser
        private static void UpdateTable(IDbConnection conn, IDbTransaction tran, string table, string column, string names, string qualityKey)
        {
            var rows = conn.Query($"SELECT \"Id\", \"{column}\" AS \"Json\", {names} FROM \"{table}\"", transaction: tran)
                .Cast<System.Collections.Generic.IDictionary<string, object>>()
                .ToList();

            foreach (var row in rows)
            {
                var json = row["Json"] as string;

                if (string.IsNullOrWhiteSpace(json))
                {
                    continue;
                }

                var root = JsonNode.Parse(json);
                var quality = qualityKey == null ? root : root?[qualityKey];

                if (quality?["quality"]?.GetValue<int>() != PreprintPdf || quality["revision"]?["version"]?.GetValue<int>() != 1)
                {
                    continue;
                }

                var text = string.Join(" ", row.Where(c => c.Key != "Id" && c.Key != "Json").Select(c => c.Value as string ?? string.Empty));

                if (ArxivVersion.IsMatch(text))
                {
                    continue;
                }

                quality["revision"]["version"] = 0;

                conn.Execute($"UPDATE \"{table}\" SET \"{column}\" = @Json WHERE \"Id\" = @Id",
                    new { Id = row["Id"], Json = root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }) },
                    transaction: tran);
            }
        }
    }
}
