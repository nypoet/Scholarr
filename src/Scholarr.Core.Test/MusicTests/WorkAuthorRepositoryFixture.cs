using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    // #87: every author of a work is stored, in the paper's order
    [TestFixture]
    public class WorkAuthorRepositoryFixture : DbTest<WorkAuthorRepository, WorkAuthor>
    {
        private Work _work;

        [SetUp]
        public void Setup()
        {
            var metadata = new ResearcherMetadata { ForeignResearcherId = "A5059809226", TitleSlug = "A5059809226", Name = "Thaier S. Hayajneh", SortName = "thaier s. hayajneh", NameLastFirst = "Hayajneh, Thaier S.", SortNameLastFirst = "hayajneh, thaier s." };
            Db.Insert(metadata);
            Db.Insert(new Researcher { ResearcherMetadataId = metadata.Id, CleanName = "thaiershayajneh", Path = "/papers/Hayajneh" });

            _work = GivenWork("W1", metadata.Id);
            _work.WorkAuthors = Researchers("Bassam J. Mohd", "Thaier S. Hayajneh", "Unknown Person");
        }

        private Work GivenWork(string id, int metadataId)
        {
            var work = new Work { ResearcherMetadataId = metadataId, ForeignWorkId = id, TitleSlug = id, Title = id, CleanTitle = id };
            Db.Insert(work);
            return work;
        }

        private static List<WorkAuthor> Researchers(params string[] names)
        {
            return names.Select((name, index) => new WorkAuthor
            {
                Position = index + 1,
                Name = name,
                ForeignResearcherId = name.Contains("Hayajneh") ? "A5059809226" : name.Contains("Unknown") ? null : "A1"
            }).ToList();
        }

        private List<WorkAuthor> Stored() => Subject.GetByWorks(new List<int> { _work.Id });

        [Test]
        public void should_keep_the_papers_order_and_name_the_researcher_in_the_library()
        {
            Subject.Save(new List<Work> { _work });

            Stored().Select(a => a.Name).Should().Equal("Bassam J. Mohd", "Thaier S. Hayajneh", "Unknown Person");
            Stored().Select(a => a.ResearcherId).Should().Equal(null, 1, null);
            Stored().Last().ForeignResearcherId.Should().BeNull();
        }

        [Test]
        public void a_work_from_the_database_should_load_its_authors()
        {
            Subject.Save(new List<Work> { _work });

            Db.All<Work>().Single().WorkAuthors.Value.Should().HaveCount(3);
        }

        [Test]
        public void should_replace_a_changed_list_and_leave_an_unchanged_one()
        {
            Subject.Save(new List<Work> { _work });
            var before = Stored().Select(a => a.Id).ToList();

            Subject.Save(new List<Work> { _work });
            Stored().Select(a => a.Id).Should().Equal(before);

            _work.WorkAuthors = Researchers("Thaier S. Hayajneh", "Bassam J. Mohd");
            Subject.Save(new List<Work> { _work });
            Stored().Select(a => a.Name).Should().Equal("Thaier S. Hayajneh", "Bassam J. Mohd");
        }

        [Test]
        public void a_work_without_a_list_should_keep_its_stored_authors()
        {
            Subject.Save(new List<Work> { _work });

            _work.WorkAuthors = null;
            Subject.Save(new List<Work> { _work });
            _work.WorkAuthors = new List<WorkAuthor>();
            Subject.Save(new List<Work> { _work });

            Stored().Should().HaveCount(3);
        }

        [Test]
        public void cleanup_should_remove_only_the_authors_of_deleted_works()
        {
            var deleted = GivenWork("W2", _work.ResearcherMetadataId);
            deleted.WorkAuthors = Researchers("Bassam J. Mohd");
            Subject.Save(new List<Work> { _work, deleted });
            Db.Delete(deleted);

            Mocker.Resolve<CleanupOrphanedWorkAuthors>().Clean();

            AllStoredModels.Should().HaveCount(3).And.OnlyContain(a => a.WorkId == _work.Id);
        }
    }
}
