using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MusicTests
{
    // #87: every author of a work is stored, in the paper's order
    [TestFixture]
    public class WorkAuthorRepositoryFixture : DbTest<WorkAuthorRepository, WorkAuthor>
    {
        private Book _work;

        [SetUp]
        public void Setup()
        {
            var metadata = new AuthorMetadata { ForeignAuthorId = "A5059809226", TitleSlug = "A5059809226", Name = "Thaier S. Hayajneh", SortName = "thaier s. hayajneh", NameLastFirst = "Hayajneh, Thaier S.", SortNameLastFirst = "hayajneh, thaier s." };
            Db.Insert(metadata);
            Db.Insert(new Author { AuthorMetadataId = metadata.Id, CleanName = "thaiershayajneh", Path = "/papers/Hayajneh" });

            _work = GivenWork("W1", metadata.Id);
            _work.WorkAuthors = Authors("Bassam J. Mohd", "Thaier S. Hayajneh", "Unknown Person");
        }

        private Book GivenWork(string id, int metadataId)
        {
            var work = new Book { AuthorMetadataId = metadataId, ForeignBookId = id, TitleSlug = id, Title = id, CleanTitle = id };
            Db.Insert(work);
            return work;
        }

        private static List<WorkAuthor> Authors(params string[] names)
        {
            return names.Select((name, index) => new WorkAuthor
            {
                Position = index + 1,
                Name = name,
                ForeignAuthorId = name.Contains("Hayajneh") ? "A5059809226" : name.Contains("Unknown") ? null : "A1"
            }).ToList();
        }

        private List<WorkAuthor> Stored() => Subject.GetByBooks(new List<int> { _work.Id });

        [Test]
        public void should_keep_the_papers_order_and_name_the_researcher_in_the_library()
        {
            Subject.Save(new List<Book> { _work });

            Stored().Select(a => a.Name).Should().Equal("Bassam J. Mohd", "Thaier S. Hayajneh", "Unknown Person");
            Stored().Select(a => a.AuthorId).Should().Equal(null, 1, null);
            Stored().Last().ForeignAuthorId.Should().BeNull();
        }

        [Test]
        public void a_work_from_the_database_should_load_its_authors()
        {
            Subject.Save(new List<Book> { _work });

            Db.All<Book>().Single().WorkAuthors.Value.Should().HaveCount(3);
        }

        [Test]
        public void should_replace_a_changed_list_and_leave_an_unchanged_one()
        {
            Subject.Save(new List<Book> { _work });
            var before = Stored().Select(a => a.Id).ToList();

            Subject.Save(new List<Book> { _work });
            Stored().Select(a => a.Id).Should().Equal(before);

            _work.WorkAuthors = Authors("Thaier S. Hayajneh", "Bassam J. Mohd");
            Subject.Save(new List<Book> { _work });
            Stored().Select(a => a.Name).Should().Equal("Thaier S. Hayajneh", "Bassam J. Mohd");
        }

        [Test]
        public void a_work_without_a_list_should_keep_its_stored_authors()
        {
            Subject.Save(new List<Book> { _work });

            _work.WorkAuthors = null;
            Subject.Save(new List<Book> { _work });
            _work.WorkAuthors = new List<WorkAuthor>();
            Subject.Save(new List<Book> { _work });

            Stored().Should().HaveCount(3);
        }

        [Test]
        public void cleanup_should_remove_only_the_authors_of_deleted_works()
        {
            var deleted = GivenWork("W2", _work.AuthorMetadataId);
            deleted.WorkAuthors = Authors("Bassam J. Mohd");
            Subject.Save(new List<Book> { _work, deleted });
            Db.Delete(deleted);

            Mocker.Resolve<CleanupOrphanedWorkAuthors>().Clean();

            AllStoredModels.Should().HaveCount(3).And.OnlyContain(a => a.BookId == _work.Id);
        }
    }
}
