using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests.BookRepositoryTests
{
    [TestFixture]
    public class WorkServiceFixture : CoreTest<WorkService>
    {
        private List<Work> _works;

        [SetUp]
        public void Setup()
        {
            _works = new List<Work>();
            _works.Add(new Work
            {
                Title = "ANThology",
                CleanTitle = "anthology",
                ResearcherMetadata = new ResearcherMetadata
                {
                    Name = "Author"
                }
            });

            _works.Add(new Work
            {
                Title = "+",
                CleanTitle = "",
                ResearcherMetadata = new ResearcherMetadata
                {
                    Name = "Author"
                }
            });

            Mocker.GetMock<IWorkRepository>()
                .Setup(s => s.GetWorksByResearcherMetadataId(It.IsAny<int>()))
                .Returns(_works);
        }

        // #142
        [Test]
        public void should_load_the_files_of_a_work_before_deleting_it()
        {
            var deleted = false;
            var loadedFirst = false;
            var files = new Mock<LazyLoaded<List<WorkFile>>>();
            files.Setup(f => f.LazyLoad()).Callback(() => loadedFirst = !deleted);

            Mocker.GetMock<IWorkRepository>().Setup(r => r.Get(1)).Returns(new Work { Id = 1, Researcher = new Researcher(), WorkFiles = files.Object });
            Mocker.GetMock<IWorkRepository>().Setup(r => r.Delete(1)).Callback(() => deleted = true);

            Subject.DeleteWork(1, true);

            loadedFirst.Should().BeTrue();
        }

        // #87
        [Test]
        public void should_save_authors_when_works_are_inserted_or_updated()
        {
            _works.ForEach(b => b.ResearcherMetadataId = 1);

            Mocker.GetMock<ICitekeyService>()
                .Setup(s => s.SaveWithKeys(_works, It.IsAny<System.Action>()))
                .Callback<List<Work>, System.Action>((_, save) => save());

            Subject.InsertMany(_works);
            Subject.UpdateMany(_works);

            Mocker.GetMock<IWorkAuthorRepository>().Verify(r => r.Save(_works), Times.Exactly(2));
            Mocker.GetMock<IWorkRepository>().Verify(r => r.InsertMany(_works), Times.Once());
            Mocker.GetMock<IWorkRepository>().Verify(r => r.UpdateMany(_works), Times.Once());
        }

        private void GivenSimilarWork()
        {
            _works.Add(new Work
            {
                Title = "ANThology2",
                CleanTitle = "anthology2",
                ResearcherMetadata = new ResearcherMetadata
                {
                    Name = "Author"
                }
            });
        }

        [TestCase("ANTholog", "ANThology")]
        [TestCase("antholoyg", "ANThology")]
        [TestCase("ANThology CD", "ANThology")]
        [TestCase("ANThology CD xxxx (Remastered) - [Oh please why do they do this?]", "ANThology")]
        [TestCase("+ (Plus) - I feel the need for redundant information in the title field", "+")]
        public void should_find_work_in_db_by_inexact_title(string title, string expected)
        {
            var work = Subject.FindByTitleInexact(0, title);

            work.Should().NotBeNull();
            work.Title.Should().Be(expected);
        }

        [TestCase("ANTholog")]
        [TestCase("antholoyg")]
        [TestCase("ANThology CD")]
        [TestCase("÷")]
        [TestCase("÷ (Divide)")]
        public void should_not_find_work_in_db_by_inexact_title_when_two_similar_matches(string title)
        {
            GivenSimilarWork();
            var work = Subject.FindByTitleInexact(0, title);

            work.Should().BeNull();
        }
    }
}
