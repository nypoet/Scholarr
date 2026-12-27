using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dapper;
using FluentMigrator;
using Scholarr.Core.Datastore.Migration.Framework;

namespace Scholarr.Core.Datastore.Migration
{
    // Scholarr's own names for its tables and columns (#133). Both databases rename in place, so no row is copied.
    [Migration(174)]
    public class database_names : ScholarrMigrationBase
    {
        private static readonly Dictionary<string, string> Tables = new ()
        {
            { "AuthorMetadata", "ResearcherMetadata" },
            { "Authors", "Researchers" },
            { "BookFiles", "WorkFiles" },
            { "Books", "Works" },
            { "Editions", "WorkVersions" },
            { "Series", "Collections" },
            { "SeriesBookLink", "CollectionWorkLink" }
        };

        private static readonly Dictionary<string, string> Columns = new ()
        {
            { "AnyEditionOk", "AnyVersionOk" },
            { "AuthorFolderFormat", "ResearcherFolderFormat" },
            { "AuthorId", "ResearcherId" },
            { "AuthorMetadataId", "ResearcherMetadataId" },
            { "BookFileId", "WorkFileId" },
            { "BookId", "WorkId" },
            { "BookIds", "WorkIds" },
            { "EditionId", "VersionId" },
            { "ForeignAuthorId", "ForeignResearcherId" },
            { "ForeignBookId", "ForeignWorkId" },
            { "ForeignEditionId", "ForeignVersionId" },
            { "ForeignSeriesId", "ForeignCollectionId" },
            { "OnAuthorAdded", "OnResearcherAdded" },
            { "OnAuthorDelete", "OnResearcherDelete" },
            { "OnBookDelete", "OnWorkDelete" },
            { "OnBookFileDelete", "OnWorkFileDelete" },
            { "OnBookFileDeleteForUpgrade", "OnWorkFileDeleteForUpgrade" },
            { "ParsedBookInfo", "ParsedWorkInfo" },
            { "RelatedBooks", "RelatedWorks" },
            { "RenameBooks", "RenameWorks" },
            { "SeriesId", "CollectionId" },
            { "SeriesPosition", "CollectionPosition" },
            { "SkipSeriesSecondary", "SkipCollectionSecondary" },
            { "StandardBookFormat", "StandardWorkFormat" }
        };

        protected override void MainDbUpgrade()
        {
            IfDatabase("sqlite").Execute.WithConnection((conn, tran) =>
            {
                RenameTables(conn, tran, "SELECT \"t\".\"name\" AS \"Table\", \"c\".\"name\" AS \"Name\" FROM \"sqlite_master\" \"t\" JOIN pragma_table_info(\"t\".\"name\") \"c\" WHERE \"t\".\"type\" = 'table'");
                RenameSqliteIndexes(conn, tran);
            });

            IfDatabase("postgres").Execute.WithConnection((conn, tran) =>
            {
                RenameTables(conn, tran, "SELECT table_name AS \"Table\", column_name AS \"Name\" FROM information_schema.columns WHERE table_schema = current_schema()");
                RenamePostgresIndexes(conn, tran);
            });
        }

        private static void RenameTables(IDbConnection conn, IDbTransaction tran, string columnsSql)
        {
            foreach (var column in conn.Query<Column174>(columnsSql, transaction: tran).Where(c => Columns.ContainsKey(c.Name)).ToList())
            {
                conn.Execute($"ALTER TABLE \"{column.Table}\" RENAME COLUMN \"{column.Name}\" TO \"{Columns[column.Name]}\"", transaction: tran);
            }

            foreach (var (from, to) in Tables)
            {
                conn.Execute($"ALTER TABLE \"{from}\" RENAME TO \"{to}\"", transaction: tran);
            }
        }

        // SQLite can't rename an index, but its definition already has the new table and columns
        private static void RenameSqliteIndexes(IDbConnection conn, IDbTransaction tran)
        {
            var indexes = conn.Query<Index174>("SELECT \"name\" AS \"Name\", \"sql\" AS \"Sql\" FROM \"sqlite_master\" WHERE \"type\" = 'index' AND \"sql\" IS NOT NULL", transaction: tran).ToList();

            foreach (var index in indexes.Where(i => NewIndexName(i.Name) != i.Name))
            {
                conn.Execute($"DROP INDEX \"{index.Name}\"", transaction: tran);
                conn.Execute(index.Sql.Replace($"\"{index.Name}\"", $"\"{NewIndexName(index.Name)}\""), transaction: tran);
            }
        }

        private static void RenamePostgresIndexes(IDbConnection conn, IDbTransaction tran)
        {
            var indexes = conn.Query<string>("SELECT indexname FROM pg_indexes WHERE schemaname = current_schema()", transaction: tran).ToList();

            foreach (var index in indexes.Where(i => NewIndexName(i) != i))
            {
                conn.Execute($"ALTER INDEX \"{index}\" RENAME TO \"{NewIndexName(index)}\"", transaction: tran);
            }
        }

        // Such as IX_Books_AuthorMetadataId_ReleaseDate
        private static string NewIndexName(string name)
        {
            return string.Join("_", name.Split('_').Select(p => Tables.GetValueOrDefault(p) ?? Columns.GetValueOrDefault(p) ?? p));
        }

        private class Column174
        {
            public string Table { get; set; }
            public string Name { get; set; }
        }

        private class Index174
        {
            public string Name { get; set; }
            public string Sql { get; set; }
        }
    }
}
