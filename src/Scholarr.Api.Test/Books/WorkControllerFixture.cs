using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation;
using Moq;
using NUnit.Framework;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Books;
using Scholarr.Core.MediaCover;
using Scholarr.Core.ResearcherStats;
using Scholarr.Http.REST;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Books
{
    [TestFixture]
    public class WorkControllerFixture : TestBase<BookController>
    {
        private static BookResource GivenWork(int researcherId)
        {
            return new BookResource { Id = 11, AuthorId = researcherId, Editions = new List<EditionResource>() };
        }

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWork(11)).Returns(new Work { Id = 11 });
            Mocker.GetMock<IMergedWorks>().Setup(s => s.Preprints(It.IsAny<IEnumerable<string>>())).Returns(new List<WorkMerge>().ToLookup(m => m.MergedInto));
        }

        [Test]
        public void a_work_should_list_the_preprints_merged_into_it()
        {
            var merges = new List<WorkMerge> { new () { ForeignWorkId = "W1", MergedInto = "W2", Title = "A preprint" } };
            var works = new[] { "W2", "W3" }.Select((w, i) => new Work { Id = i + 1, ForeignWorkId = w, Title = w, Versions = new List<WorkVersion>(), WorkAuthors = new List<WorkAuthor>() }).ToList();
            Mocker.GetMock<IMergedWorks>().Setup(s => s.Preprints(It.IsAny<IEnumerable<string>>())).Returns(merges.ToLookup(m => m.MergedInto));
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>())).Returns(works);
            Mocker.GetMock<ICollectionWorkLinkService>().Setup(s => s.GetLinksByWork(It.IsAny<List<int>>())).Returns(new List<CollectionWorkLink>());
            Mocker.GetMock<IResearcherStatisticsService>().Setup(s => s.ResearcherStatistics()).Returns(new List<ResearcherStatistics>());

            var result = Subject.GetBooks(null, new List<int> { 1, 2 }, null);

            result[0].MergedPreprints.Should().ContainSingle(p => p.ForeignBookId == "W1" && p.Title == "A preprint");
            result[1].MergedPreprints.Should().BeEmpty();
        }

        [TestCase(2, 1)]
        [TestCase(0, 0)]
        public void saving_a_work_should_file_it_under_the_researcher_when_one_is_given(int researcherId, int moves)
        {
            Subject.UpdateBook(GivenWork(researcherId));

            Mocker.GetMock<IHandOverSharedWorks>().Verify(s => s.MoveTo(11, researcherId), Times.Exactly(moves));
            Mocker.GetMock<IWorkService>().Verify(s => s.UpdateWork(It.IsAny<Work>()), Times.Once());
        }

        [TestCase("Published", "Preprint", "Published")]
        [TestCase("", "Preprint", "Preprint")]
        [TestCase(" ", "Preprint", "Preprint")]
        [TestCase("", "", "")]
        public void should_show_another_versions_abstract_when_the_shown_one_has_none(string shown, string other, string expected)
        {
            Mocker.GetMock<IWorkVersionService>().Setup(s => s.GetWorkVersionsByWork(11)).Returns(new List<WorkVersion>
            {
                new () { Overview = other },
                new () { Overview = shown, Monitored = true }
            });

            Subject.Overview(11).Should().BeEquivalentTo(new { id = 11, overview = expected });
        }

        [TestCase(-1, true)]
        [TestCase(9, false)]
        public void choosing_a_figure_that_does_not_exist_should_be_refused(int figure, bool found)
        {
            Mocker.GetMock<IPaperFigureService>().Setup(s => s.Choose(11, figure)).Returns(found);

            Subject.Invoking(s => s.ChooseFigure(11, new ChooseFigureResource { Figure = figure })).Should().Throw<BadRequestException>();
        }

        [TestCase(null, 1)]
        [TestCase(0, 0)]
        [TestCase(2, 2)]
        public void should_list_the_figures_with_the_current_choice(int? figure, int selected)
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWork(11)).Returns(new Work { Id = 11, Figure = figure });
            Mocker.GetMock<IPaperFigureService>().Setup(s => s.GetFigures(11)).Returns(new List<byte[]> { new byte[] { 1, 2, 3 } });

            var result = Subject.GetFigures(11);

            result.Selected.Should().Be(selected);
            result.Figures.Should().Equal("data:image/jpeg;base64,AQID");
        }

        [Test]
        public void saving_without_versions_should_keep_the_stored_ones()
        {
            var stored = new List<WorkVersion> { new WorkVersion { Id = 7 } };
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWork(11)).Returns(new Work { Id = 11, Versions = stored });

            Subject.UpdateBook(new BookResource { Id = 11, Monitored = true });

            Mocker.GetMock<IWorkService>().Verify(s => s.UpdateWork(It.Is<Work>(b => b.Monitored)), Times.Once());
            Mocker.GetMock<IWorkVersionService>().Verify(s => s.UpdateMany(stored), Times.Once());
        }

        [Test]
        public void a_refused_move_should_save_nothing()
        {
            Mocker.GetMock<IHandOverSharedWorks>().Setup(s => s.MoveTo(11, 2)).Throws(new ValidationException("refused"));

            Assert.Throws<ValidationException>(() => Subject.UpdateBook(GivenWork(2)));

            Mocker.GetMock<IWorkService>().Verify(s => s.UpdateWork(It.IsAny<Work>()), Times.Never());
        }
    }
}
