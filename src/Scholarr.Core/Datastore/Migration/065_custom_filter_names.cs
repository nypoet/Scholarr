using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json.Nodes;
using Dapper;
using FluentMigrator;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // The web pages save their own filters here, under the names of their code, which changed (#132)
    [Migration(173)]
    public class custom_filter_names : ScholarrMigrationBase
    {
        private static readonly Dictionary<string, string> Types = new ()
        {
            { "authorIndex", "researcherIndex" },
            { "authors", "researchers" },
            { "bookIndex", "workIndex" },
            { "books", "works" },
            { "bookshelf", "monitoring" },
            { "bookStudio", "monitoring" }
        };

        private static readonly Dictionary<string, string> Keys = new ()
        {
            { "anyEditionOk", "anyVersionOk" },
            { "author", "researcher" },
            { "bookCount", "workCount" },
            { "bookFileCount", "workFileCount" },
            { "bookProgress", "workProgress" },
            { "lastBook", "lastWork" },
            { "nextBook", "nextWork" }
        };

        protected override void MainDbUpgrade()
        {
            Execute.WithConnection(RenameFilters);
        }

        private void RenameFilters(IDbConnection conn, IDbTransaction tran)
        {
            var rows = conn.Query<(int Id, string Type, string Filters)>("SELECT \"Id\", \"Type\", \"Filters\" FROM \"CustomFilters\"", transaction: tran).ToList();

            foreach (var (id, type, filters) in rows)
            {
                var json = filters.IsNullOrWhiteSpace() ? null : JsonNode.Parse(filters);

                foreach (var filter in (json as JsonArray ?? new JsonArray()).OfType<JsonObject>())
                {
                    if (filter["key"] is JsonValue key && Keys.TryGetValue(key.ToString(), out var name))
                    {
                        filter["key"] = name;
                    }
                }

                conn.Execute(
                    "UPDATE \"CustomFilters\" SET \"Type\" = @Type, \"Filters\" = @Filters WHERE \"Id\" = @Id",
                    new { Id = id, Type = Types.GetValueOrDefault(type, type), Filters = json?.ToJsonString() ?? filters },
                    tran);
            }
        }
    }
}
