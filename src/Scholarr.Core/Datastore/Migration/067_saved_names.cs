using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dapper;
using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Scholarr's own names where they are saved as values: background jobs, two settings and releases (#133)
    [Migration(175)]
    public class saved_names : ScholarrMigrationBase
    {
        private static readonly Dictionary<string, string> Commands = new ()
        {
            { "AuthorSearch", "ResearcherSearch" },
            { "BookSearch", "WorkSearch" },
            { "BulkMoveAuthor", "BulkMoveResearcher" },
            { "BulkRefreshAuthor", "BulkRefreshResearcher" },
            { "BulkRefreshBook", "BulkRefreshWork" },
            { "CutoffUnmetBookSearch", "CutoffUnmetWorkSearch" },
            { "DownloadedBooksScan", "DownloadedWorksScan" },
            { "MissingBookSearch", "MissingWorkSearch" },
            { "MoveAuthor", "MoveResearcher" },
            { "RefreshAuthor", "RefreshResearcher" },
            { "RefreshBook", "RefreshWork" },
            { "RenameAuthor", "RenameResearcher" }
        };

        private static readonly Dictionary<string, string> ReleaseFields = new ()
        {
            { "author", "researcher" },
            { "book", "work" },
            { "foreignBookId", "foreignWorkId" }
        };

        protected override void MainDbUpgrade()
        {
            foreach (var (from, to) in Commands)
            {
                Update.Table("Commands").Set(new { Name = to }).Where(new { Name = from });
                Execute.Sql($"UPDATE \"ScheduledTasks\" SET \"TypeName\" = REPLACE(\"TypeName\", '.{from}Command', '.{to}Command') WHERE \"TypeName\" LIKE '%.{from}Command'");
            }

            Execute.Sql("UPDATE \"Config\" SET \"Key\" = 'autounmonitorpreviouslydownloadedworks' WHERE \"Key\" = 'autounmonitorpreviouslydownloadedbooks'");
            Execute.Sql("UPDATE \"Config\" SET \"Value\" = 'WorkReleaseDate' WHERE \"Key\" = 'filedate' AND LOWER(\"Value\") = 'bookreleasedate'");

            Execute.WithConnection((conn, tran) =>
            {
                RenameReleaseFields(conn, tran, "DownloadHistory");
                RenameReleaseFields(conn, tran, "PendingReleases");
            });
        }

        private static void RenameReleaseFields(IDbConnection conn, IDbTransaction tran, string table)
        {
            var rows = conn.Query<Release175>($"SELECT \"Id\", \"Release\" FROM \"{table}\" WHERE \"Release\" IS NOT NULL", transaction: tran).ToList();
            var changed = rows.Select(r => new { r.Id, Release = NewFields(r.Release) }).Where(r => r.Release != null).ToList();

            conn.Execute($"UPDATE \"{table}\" SET \"Release\" = @Release WHERE \"Id\" = @Id", changed, tran);
        }

        // Null when there is nothing to change
        private static string NewFields(string release)
        {
            try
            {
                if (JsonNode.Parse(release) is not JsonObject json || !ReleaseFields.Keys.Any(json.ContainsKey))
                {
                    return null;
                }

                foreach (var (from, to) in ReleaseFields)
                {
                    if (json.Remove(from, out var value))
                    {
                        json[to] = value;
                    }
                }

                return json.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private class Release175
        {
            public int Id { get; set; }
            public string Release { get; set; }
        }
    }
}
