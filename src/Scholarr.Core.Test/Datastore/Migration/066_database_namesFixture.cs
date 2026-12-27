using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Datastore.Migration;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common.Datastore;

namespace Scholarr.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class database_namesFixture : MigrationTest<database_names>
    {
        private static readonly string[] OldWords = { "Author", "Book", "Edition", "Series" };

        // A paper's own authors, and a kind of file
        private static readonly string[] Right = { "WorkAuthors", "WorkAuthorsTruncated", "IsEbook" };

        private IDirectDataMapper _db;

        private void GivenLibrary()
        {
            _db = WithMigrationTestDb(m =>
            {
                m.Insert.IntoTable("AuthorMetadata").Row(new { Id = 5, ForeignAuthorId = "A5059809226", TitleSlug = "A5059809226", Name = "Thaier Hayajneh", Status = 0, Images = "[]", Aliases = "[]", SortName = "thaier hayajneh", NameLastFirst = "Hayajneh, Thaier", SortNameLastFirst = "hayajneh, thaier" });
                m.Insert.IntoTable("Authors").Row(new { Id = 3, CleanName = "thaierhayajneh", Path = "/papers/hayajneh", Monitored = true, AuthorMetadataId = 5, QualityProfileId = 1, MetadataProfileId = 1, MonitorNewItems = 0 });
                m.Insert.IntoTable("Books").Row(new { Id = 7, AuthorMetadataId = 5, ForeignBookId = "W1", TitleSlug = "W1", Title = "A Paper", CleanTitle = "apaper", Monitored = true, AnyEditionOk = true, RelatedBooks = "[]" });
                m.Insert.IntoTable("Editions").Row(new { Id = 9, BookId = 7, ForeignEditionId = "V1", Title = "A Paper", TitleSlug = "V1", Images = "[]", Monitored = true, ManualAdd = false });
                m.Insert.IntoTable("BookFiles").Row(new { Id = 11, EditionId = 9, Quality = "{}", Size = 1000, Path = "/papers/hayajneh/a.pdf", Part = 1, IndexerFlags = 0 });
                m.Insert.IntoTable("Series").Row(new { Id = 13, ForeignSeriesId = "S1", Title = "A Collection", Numbered = false, WorkCount = 1, PrimaryWorkCount = 1 });
                m.Insert.IntoTable("SeriesBookLink").Row(new { Id = 15, SeriesId = 13, BookId = 7, IsPrimary = true, SeriesPosition = 2 });
                m.Insert.IntoTable("History").Row(new { Id = 17, SourceTitle = "A Paper", Date = DateTime.UtcNow, Quality = "{}", Data = "{}", EventType = 1, AuthorId = 3, BookId = 7 });
            });
        }

        [Test]
        public void should_keep_every_row_and_its_links()
        {
            GivenLibrary();

            var row = _db.Query(@"SELECT ""Researchers"".""Path"" AS ""Folder"", ""ResearcherMetadata"".""ForeignResearcherId"" AS ""Researcher"", ""Works"".""ForeignWorkId"" AS ""Work"",
                                         ""WorkVersions"".""ForeignVersionId"" AS ""Version"", ""WorkFiles"".""Path"" AS ""File"", ""Collections"".""Title"" AS ""Collection"", ""History"".""Id"" AS ""History""
                                  FROM ""Researchers""
                                  JOIN ""ResearcherMetadata"" ON ""ResearcherMetadata"".""Id"" = ""Researchers"".""ResearcherMetadataId""
                                  JOIN ""Works"" ON ""Works"".""ResearcherMetadataId"" = ""ResearcherMetadata"".""Id""
                                  JOIN ""WorkVersions"" ON ""WorkVersions"".""WorkId"" = ""Works"".""Id""
                                  JOIN ""WorkFiles"" ON ""WorkFiles"".""VersionId"" = ""WorkVersions"".""Id""
                                  JOIN ""CollectionWorkLink"" ON ""CollectionWorkLink"".""WorkId"" = ""Works"".""Id"" AND ""CollectionWorkLink"".""CollectionPosition"" = 2
                                  JOIN ""Collections"" ON ""Collections"".""Id"" = ""CollectionWorkLink"".""CollectionId""
                                  JOIN ""History"" ON ""History"".""WorkId"" = ""Works"".""Id"" AND ""History"".""ResearcherId"" = ""Researchers"".""Id""").Should().ContainSingle().Subject;

            row.Values.Select(v => v.ToString()).Should().Equal("/papers/hayajneh", "A5059809226", "W1", "V1", "/papers/hayajneh/a.pdf", "A Collection", "17");
        }

        [Test]
        public void no_table_column_or_index_should_have_an_old_name()
        {
            GivenLibrary();

            Names().Should().NotBeEmpty().And.NotContain(n => OldWords.Any(n.Contains));
        }

        [Test]
        public void should_keep_what_the_indexes_do()
        {
            GivenLibrary();

            var indexes = Names().Where(n => n.StartsWith("IX_")).ToList();

            indexes.Should().Contain(new[] { "IX_Works_ResearcherMetadataId_ReleaseDate", "IX_History_WorkId_Date", "IX_WorkFiles_Path", "IX_ResearcherMetadata_ForeignResearcherId" });

            // Still unique
            Action again = () => _db.Query("INSERT INTO \"WorkMerges\" (\"ForeignWorkId\", \"MergedInto\", \"Merged\", \"Title\", \"Monitored\", \"MergedIntoMonitored\", \"FileIds\", \"HistoryIds\") VALUES ('W1', 'W2', '2026-01-01', 'A', true, true, '[]', '[]')");
            again();
            again.Should().Throw<Exception>();
        }

        private List<string> Names()
        {
            var sql = PostgresDatabase.GetTestOptions().Host.IsNotNullOrWhiteSpace()
                ? "SELECT table_name AS \"Name\" FROM information_schema.columns WHERE table_schema = current_schema() UNION SELECT column_name FROM information_schema.columns WHERE table_schema = current_schema() UNION SELECT indexname FROM pg_indexes WHERE schemaname = current_schema()"
                : "SELECT \"name\" AS \"Name\" FROM \"sqlite_master\" WHERE \"type\" IN ('table', 'index') UNION SELECT \"c\".\"name\" FROM \"sqlite_master\" \"t\" JOIN pragma_table_info(\"t\".\"name\") \"c\" WHERE \"t\".\"type\" = 'table'";

            return _db.Query(sql).Select(r => Right.Aggregate(r["Name"].ToString(), (name, right) => name.Replace(right, string.Empty))).ToList();
        }
    }
}
