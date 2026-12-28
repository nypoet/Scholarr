using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using FluentValidation;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MusicTests
{
    [TestFixture]
    public class HandOverSharedWorksFixture : CoreTest<HandOverSharedWorksService>
    {
        private Researcher _hayajneh;
        private Researcher _mohd;
        private Researcher _yousef;
        private Work _own;
        private Work _shared;
        private WorkFile _file;
        private List<string> _steps;

        [SetUp]
        public void Setup()
        {
            // Added in the order Yousef, Hayajneh, Mohd
            _hayajneh = GivenResearcher(1, "A1", 2);
            _mohd = GivenResearcher(2, "A2", 3);
            _yousef = GivenResearcher(3, "A3", 1);
            _own = GivenWork(10, "A1", null, "A99");
            _shared = GivenWork(11, "A2", "A1");
            _file = new WorkFile { Id = 5, Path = "/papers/hayajneh/shared.pdf" };
            _steps = new List<string>();

            Mocker.GetMock<IResearcherService>().Setup(s => s.GetAllResearchers()).Returns(new List<Researcher> { _hayajneh, _mohd, _yousef });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorksByResearcher(1)).Returns(new List<Work> { _own, _shared });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>())).Returns(new List<Work> { _shared });
            Mocker.GetMock<IWorkService>().Setup(s => s.SetResearcher(It.IsAny<List<Work>>(), It.IsAny<Researcher>()))
                .Callback<List<Work>, Researcher>((b, a) => _steps.Add($"{string.Join(",", b.Select(x => x.Id))} to {a.Id}"));
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(11)).Returns(new List<WorkFile> { _file });
            Mocker.GetMock<IRenameWorkFileService>().Setup(s => s.RenameFiles(It.IsAny<List<WorkFile>>(), It.IsAny<Researcher>()))
                .Callback<List<WorkFile>, Researcher>((f, a) => _steps.Add($"move {f.Single().Id} to {a.Id}"));
            Mocker.GetMock<IDeleteMediaFiles>().Setup(s => s.DeleteTrackFile(_hayajneh, _file)).Callback(() => _steps.Add("delete 5"));
        }

        private static Researcher GivenResearcher(int id, string foreignId, int day)
        {
            return new Researcher { Id = id, ResearcherMetadataId = id * 10, Added = new DateTime(2026, 12, day), Metadata = new ResearcherMetadata { ForeignResearcherId = foreignId, Name = foreignId } };
        }

        private static List<WorkAuthor> Researchers(params string[] ids)
        {
            return ids.Select(a => new WorkAuthor { ForeignResearcherId = a, ResearcherId = a is "A1" or "A2" or "A3" ? int.Parse(a.Substring(1)) : null }).ToList();
        }

        private static Work GivenWork(int id, params string[] researchers)
        {
            return new Work { Id = id, ForeignWorkId = "W" + id, WorkAuthors = Researchers(researchers) };
        }

        private void GivenProviderLists(params string[] researchers)
        {
            Mocker.GetMock<IProvideWorkInfo>().Setup(s => s.GetWorkInfo("W11"))
                .Returns(Tuple.Create("A2", GivenWork(11, researchers), new List<ResearcherMetadata>()))
                .Callback(() => _steps.Add("look up"));
        }

        [Test]
        public void deleting_the_home_should_hand_its_shared_works_over_and_move_their_files()
        {
            Subject.Handle(new ResearcherDeletingEvent(_hayajneh, false));

            _steps.Should().Equal("11 to 2", "move 5 to 2");
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<WorksHandedOverEvent>(e => e.From == _hayajneh && e.To == _mohd && e.Works.Single() == _shared)), Times.Once());
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<WorkEditedEvent>(e => e.Work == _shared)), Times.Once());
        }

        [Test]
        public void deleting_the_home_with_its_files_should_delete_the_file_before_the_work_moves()
        {
            Subject.Handle(new ResearcherDeletingEvent(_hayajneh, true));

            _steps.Should().Equal("delete 5", "11 to 2");
        }

        [Test]
        public void a_file_that_cannot_be_deleted_should_not_stop_the_handover()
        {
            Mocker.GetMock<IDeleteMediaFiles>().Setup(s => s.DeleteTrackFile(_hayajneh, _file)).Throws(new IOException());

            Subject.Handle(new ResearcherDeletingEvent(_hayajneh, true));

            _steps.Should().Equal("11 to 2");
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_choose_the_researcher_who_was_added_first()
        {
            _shared.WorkAuthors = Researchers("A2", "A1", "A3");

            Subject.Handle(new ResearcherDeletingEvent(_hayajneh, false));

            _steps.First().Should().Be("11 to 3");
        }

        [Test]
        public void should_hand_over_a_work_the_provider_no_longer_credits_to_its_home()
        {
            GivenProviderLists("A2", "A98");

            Subject.HandOverUncredited(_hayajneh, new List<Work> { _own });

            _steps.Should().Equal("look up", "11 to 2", "move 5 to 2");
            _shared.WorkAuthors.Value.Select(w => w.ForeignResearcherId).Should().Equal("A2", "A98");
        }

        [Test]
        public void should_keep_a_missing_work_that_still_credits_its_home()
        {
            GivenProviderLists("A2", "A1");

            Subject.HandOverUncredited(_hayajneh, new List<Work> { _own });

            _steps.Should().Equal("look up");
        }

        [Test]
        public void should_keep_a_missing_work_that_credits_nobody_else_in_the_library()
        {
            GivenProviderLists("A98");

            Subject.HandOverUncredited(_hayajneh, new List<Work>());

            _steps.Should().Equal("look up");
        }

        [Test]
        public void should_not_look_up_works_that_are_listed()
        {
            Subject.HandOverUncredited(_hayajneh, new List<Work> { _own, _shared });

            Mocker.GetMock<IProvideWorkInfo>().Verify(s => s.GetWorkInfo(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_stop_when_the_provider_fails_but_not_when_the_work_is_gone()
        {
            Mocker.GetMock<IProvideWorkInfo>().Setup(s => s.GetWorkInfo("W11")).Throws(new WorkNotFoundException("W11"));
            Subject.HandOverUncredited(_hayajneh, new List<Work>());

            Mocker.GetMock<IProvideWorkInfo>().Setup(s => s.GetWorkInfo("W11")).Throws(new MetadataProviderException("down"));
            Assert.Throws<MetadataProviderException>(() => Subject.HandOverUncredited(_hayajneh, new List<Work>()));

            _steps.Should().BeEmpty();
        }

        // Files 5 and 6 of work 11; the move works for the files listed
        private void GivenMove(params int[] movable)
        {
            _hayajneh.Path = "/papers/hayajneh".AsOsAgnostic();
            _mohd.Path = "/papers/mohd".AsOsAgnostic();
            _shared.ResearcherMetadataId = 10;

            var files = new[] { 5, 6 }.Select(i => new WorkFile { Id = i, Path = $"/papers/hayajneh/{i}.pdf".AsOsAgnostic() }).ToList();

            Mocker.GetMock<IResearcherService>().Setup(s => s.GetResearcherByMetadataId(10)).Returns(_hayajneh);
            Mocker.GetMock<IResearcherService>().Setup(s => s.GetResearcher(It.IsAny<int>())).Returns<int>(i => new[] { _hayajneh, _mohd, _yousef }.Single(a => a.Id == i));
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(11)).Returns(files);
            Mocker.GetMock<IRenameWorkFileService>().Setup(s => s.RenameFiles(It.IsAny<List<WorkFile>>(), It.IsAny<Researcher>()))
                .Callback<List<WorkFile>, Researcher>((f, a) =>
                {
                    _steps.Add($"move {string.Join(",", f.Select(x => x.Id))} to {a.Id}");
                    f.Where(x => movable.Contains(x.Id)).ToList().ForEach(x => x.Path = Path.Combine(a.Path, x.Id + ".pdf"));
                });
        }

        [Test]
        public void choosing_a_home_should_move_the_work_and_its_files()
        {
            GivenMove(5, 6);

            Subject.MoveTo(11, 2);

            _steps.Should().Equal("11 to 2", "move 5,6 to 2");
            Mocker.Resolve<IMediaFileService>().GetFilesByWork(11).Should().OnlyContain(f => f.Researcher.Value == _mohd);
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<WorksHandedOverEvent>(e => e.From == _hayajneh && e.To == _mohd)), Times.Once());
        }

        [Test]
        public void choosing_the_current_home_should_change_nothing()
        {
            GivenMove(5, 6);

            Subject.MoveTo(11, 1);

            _steps.Should().BeEmpty();
        }

        [Test]
        public void should_refuse_a_home_that_is_not_an_researcher_of_the_work()
        {
            GivenMove(5, 6);

            Assert.Throws<ValidationException>(() => Subject.MoveTo(11, 3)).Errors.Single().PropertyName.Should().Be("AuthorId");

            _steps.Should().BeEmpty();
        }

        [Test]
        public void should_put_everything_back_when_a_file_cannot_be_moved()
        {
            GivenMove(5);

            Assert.Throws<ValidationException>(() => Subject.MoveTo(11, 2)).Errors.Single().PropertyName.Should().Be("AuthorId");

            _steps.Should().Equal("11 to 2", "move 5,6 to 2", "11 to 1", "move 5 to 1");
            Mocker.GetMock<IEventAggregator>().Verify(s => s.PublishEvent(It.Is<WorksHandedOverEvent>(e => e.From == _mohd && e.To == _hayajneh)), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void moving_many_works_should_carry_on_when_one_cannot_move()
        {
            GivenMove(5, 6);
            var works = new[] { 21, 22, 11 }.Select(id => new Work { Id = id, ResearcherMetadataId = 10, WorkAuthors = Researchers("A1", id == 22 ? "A2" : "A99") }).ToList();
            works[2] = _shared;

            Mocker.GetMock<IWorkService>().Setup(s => s.GetWorks(It.IsAny<IEnumerable<int>>()))
                .Returns<IEnumerable<int>>(ids => works.Where(w => ids.Contains(w.Id)).ToList());
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWork(22)).Throws(new IOException());

            Subject.Execute(new MoveWorksCommand { WorkIds = new List<int> { 21, 22, 11 }, ResearcherId = 2 });

            // 21 isn't Mohd's, and 22 can't be read
            _steps.Should().Equal("11 to 2", "move 5,6 to 2");
            ExceptionVerification.ExpectedWarns(1);
            ExceptionVerification.ExpectedErrors(1);
        }
    }
}
