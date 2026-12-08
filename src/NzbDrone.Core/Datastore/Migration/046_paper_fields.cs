using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using Dapper;
using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;
using NzbDrone.Core.MetadataSource.Arxiv;

namespace NzbDrone.Core.Datastore.Migration
{
    // Paper fields on works (docs/metadata-mapping.md). DOI and arXiv ID were only kept in the
    // work's links; copy them into the new columns so they work before the next refresh. The
    // other fields are filled by the next refresh.
    [Migration(046)]
    public class paper_fields : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            Alter.Table("Books")
                .AddColumn("Doi").AsString().Nullable()
                .AddColumn("ArxivId").AsString().Nullable()
                .AddColumn("VenueId").AsString().Nullable()
                .AddColumn("VenueName").AsString().Nullable()
                .AddColumn("CitationCount").AsInt32().WithDefaultValue(0)
                .AddColumn("IsRetracted").AsBoolean().WithDefaultValue(false)
                .AddColumn("OpenAccessStatus").AsString().Nullable();

            Create.Index().OnTable("Books").OnColumn("Doi");
            Create.Index().OnTable("Books").OnColumn("ArxivId");

            Execute.WithConnection(CopyIdentifiersFromLinks);
        }

        private void CopyIdentifiersFromLinks(IDbConnection conn, IDbTransaction tran)
        {
            var rows = conn.Query<BookLinks46>("SELECT \"Id\", \"Links\" FROM \"Books\"", transaction: tran)
                .Select(Identifiers)
                .Where(r => r.Doi != null || r.ArxivId != null)
                .ToList();

            conn.Execute("UPDATE \"Books\" SET \"Doi\" = @Doi, \"ArxivId\" = @ArxivId WHERE \"Id\" = @Id", rows, transaction: tran);
        }

        public static BookIds46 Identifiers(BookLinks46 row)
        {
            List<Link46> links;

            try
            {
                links = JsonSerializer.Deserialize<List<Link46>>(row.Links ?? "[]", new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (JsonException)
            {
                links = null;
            }

            string Url(string name) => links?.FirstOrDefault(l => l?.Name == name)?.Url?.Trim();

            var doi = Url("DOI")?.ToLowerInvariant().Replace("https://doi.org/", string.Empty).Replace("doi:", string.Empty);
            var arxiv = ArxivProxy.ParseId(Url("arXiv")).Id;

            return new BookIds46
            {
                Id = row.Id,
                Doi = string.IsNullOrWhiteSpace(doi) ? null : doi,
                ArxivId = string.IsNullOrWhiteSpace(arxiv) ? null : arxiv
            };
        }

        public class BookLinks46
        {
            public int Id { get; set; }
            public string Links { get; set; }
        }

        public class BookIds46
        {
            public int Id { get; set; }
            public string Doi { get; set; }
            public string ArxivId { get; set; }
        }

        public class Link46
        {
            public string Url { get; set; }
            public string Name { get; set; }
        }
    }
}
