using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class paper_fieldsFixture : MigrationTest<paper_fields>
    {
        private static object Work(int id, string links) => new
        {
            Id = id,
            AuthorMetadataId = 1,
            ForeignBookId = "W" + id,
            TitleSlug = "W" + id,
            Title = "Work " + id,
            Links = links,
            CleanTitle = "work" + id,
            Monitored = true,
            AnyEditionOk = true,
            RelatedBooks = "[]",
            MetadataSources = "{}"
        };

        [Test]
        public void should_copy_doi_and_arxiv_id_out_of_the_links()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("Books").Row(Work(1, "[{\"url\": \"https://doi.org/10.1073/PNAS.2536158123\", \"name\": \"DOI\"}, {\"url\": \"https://openalex.org/W1\", \"name\": \"OpenAlex\"}, {\"url\": \"https://arxiv.org/abs/2511.02864v2\", \"name\": \"arXiv\"}]"));
                c.Insert.IntoTable("Books").Row(Work(2, "[{\"url\": \"https://arxiv.org/abs/math/0409186\", \"name\": \"arXiv\"}]"));
                c.Insert.IntoTable("Books").Row(Work(3, "[{\"url\": \"https://openalex.org/W3\", \"name\": \"OpenAlex\"}]"));
                c.Insert.IntoTable("Books").Row(Work(4, null));
            });

            var works = db.Query<Work46>("SELECT \"Id\", \"Doi\", \"ArxivId\", \"VenueId\", \"VenueName\", \"CitationCount\", \"IsRetracted\", \"OpenAccessStatus\" FROM \"Books\" ORDER BY \"Id\"").ToList();

            works.Select(w => (w.Id, w.Doi, w.ArxivId)).Should().Equal(
                (1, "10.1073/pnas.2536158123", "2511.02864"),
                (2, null, "math/0409186"),
                (3, null, null),
                (4, null, null));

            works.Should().OnlyContain(w => w.VenueId == null && w.VenueName == null && w.CitationCount == 0 && !w.IsRetracted && w.OpenAccessStatus == null);
        }

        private class Work46
        {
            public int Id { get; set; }
            public string Doi { get; set; }
            public string ArxivId { get; set; }
            public string VenueId { get; set; }
            public string VenueName { get; set; }
            public int CitationCount { get; set; }
            public bool IsRetracted { get; set; }
            public string OpenAccessStatus { get; set; }
        }
    }
}
