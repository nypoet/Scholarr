using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.History;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.Download.CompletedDownloadServiceTests
{
    [TestFixture]
    public class ImportFixture : CoreTest<CompletedDownloadService>
    {
        private TrackedDownload _trackedDownload;
        private Researcher _researcher;

        [SetUp]
        public void Setup()
        {
            var completed = Builder<DownloadClientItem>.CreateNew()
                                                    .With(h => h.Status = DownloadItemStatus.Completed)
                                                    .With(h => h.OutputPath = new OsPath(@"C:\DropFolder\MyDownload".AsOsAgnostic()))
                                                    .With(h => h.Title = "Drone.S01E01.HDTV")
                                                    .Build();

            var remoteWork = BuildRemoteWork();

            _trackedDownload = Builder<TrackedDownload>.CreateNew()
                    .With(c => c.State = TrackedDownloadState.Downloading)
                    .With(c => c.DownloadItem = completed)
                    .With(c => c.RemoteWork = remoteWork)
                    .Build();

            _researcher = Builder<Researcher>.CreateNew()
                .Build();

            Mocker.GetMock<IDownloadClient>()
              .SetupGet(c => c.Definition)
              .Returns(new DownloadClientDefinition { Id = 1, Name = "testClient" });

            Mocker.GetMock<IProvideDownloadClient>()
                  .Setup(c => c.Get(It.IsAny<int>()))
                  .Returns(Mocker.GetMock<IDownloadClient>().Object);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.MostRecentForDownloadId(_trackedDownload.DownloadItem.DownloadId))
                  .Returns(new EntityHistory());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetResearcher("Drone.S01E01.HDTV"))
                  .Returns(remoteWork.Researcher);

            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                .Returns(new List<EntityHistory>());

            Mocker.GetMock<IProvideImportItemService>()
                .Setup(s => s.ProvideImportItem(It.IsAny<DownloadClientItem>(), It.IsAny<DownloadClientItem>()))
                .Returns<DownloadClientItem, DownloadClientItem>((i, p) => i);
        }

        private Work CreateWork(int id)
        {
            return new Work
            {
                Id = id
            };
        }

        private RemoteWork BuildRemoteWork()
        {
            return new RemoteWork
            {
                Researcher = new Researcher(),
                Works = new List<Work> { CreateWork(1) }
            };
        }

        private void GivenABadlyNamedDownload()
        {
            _trackedDownload.DownloadItem.DownloadId = "1234";
            _trackedDownload.DownloadItem.Title = "Droned Pilot"; // Set a badly named download
            Mocker.GetMock<IHistoryService>()
               .Setup(s => s.MostRecentForDownloadId(It.Is<string>(i => i == "1234")))
               .Returns(new EntityHistory() { SourceTitle = "Droned S01E01" });

            Mocker.GetMock<IParsingService>()
               .Setup(s => s.GetResearcher(It.IsAny<string>()))
               .Returns((Researcher)null);

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetResearcher("Droned S01E01"))
                .Returns(BuildRemoteWork().Researcher);
        }

        private void GivenResearcherMatch()
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetResearcher(It.IsAny<string>()))
                  .Returns(_trackedDownload.RemoteWork.Researcher);
        }

        [Test]
        public void should_not_mark_as_imported_if_all_files_were_rejected()
        {
            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision<LocalWork>(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() }, new Rejection("Rejected!")), "Test Failure"),

                               new ImportResult(
                                   new ImportDecision<LocalWork>(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv".AsOsAgnostic() }, new Rejection("Rejected!")), "Test Failure")
                           });

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent<DownloadCompletedEvent>(It.IsAny<DownloadCompletedEvent>()), Times.Never());

            AssertNotImported();
        }

        private void GivenResults(params ImportResult[] results)
        {
            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(results.ToList());

            Mocker.GetMock<IFailedDownloadService>()
                  .Setup(v => v.MarkAsFailed(It.IsAny<TrackedDownload>(), It.IsAny<string>()))
                  .Returns(true);
        }

        private static ImportResult Rejected(params Rejection[] rejections)
        {
            return new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\paper.pdf".AsOsAgnostic() }, rejections), "Test Failure");
        }

        // #65: a release whose file isn't what it claims is failed, so it's blocklisted and another is tried
        [Test]
        public void should_mark_as_failed_when_no_file_was_imported_because_a_file_is_invalid()
        {
            GivenResults(Rejected(new InvalidFileRejection("The file isn't a real PDF file")));

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IFailedDownloadService>()
                  .Verify(v => v.MarkAsFailed(_trackedDownload, "The file isn't a real PDF file"), Times.Once());
            _trackedDownload.State.Should().NotBe(TrackedDownloadState.ImportFailed);
        }

        [Test]
        public void should_wait_for_the_user_when_files_were_rejected_for_other_reasons()
        {
            GivenResults(Rejected(new Rejection("Couldn't find similar book")));

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IFailedDownloadService>()
                  .Verify(v => v.MarkAsFailed(It.IsAny<TrackedDownload>(), It.IsAny<string>()), Times.Never());
            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportFailed);
        }

        [Test]
        public void should_not_fail_a_download_when_some_of_its_files_were_imported()
        {
            GivenResults(
                new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\part1.mp3".AsOsAgnostic(), Researcher = _researcher })),
                Rejected(new InvalidFileRejection("The file isn't a real MP3 file")));

            Subject.Import(_trackedDownload);

            Mocker.GetMock<IFailedDownloadService>()
                  .Verify(v => v.MarkAsFailed(It.IsAny<TrackedDownload>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_mark_as_imported_if_no_tracks_were_parsed()
        {
            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision<LocalWork>(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() }, new Rejection("Rejected!")), "Test Failure"),

                               new ImportResult(
                                   new ImportDecision<LocalWork>(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv".AsOsAgnostic() }, new Rejection("Rejected!")), "Test Failure")
                           });

            _trackedDownload.RemoteWork.Works.Clear();

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_failed_if_nothing_found_to_import()
        {
            Mocker.GetMock<IDownloadedWorksImportService>()
                .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                .Returns(new List<ImportResult>());

            Subject.Import(_trackedDownload);

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportPending);
        }

        [Test]
        public void should_not_mark_as_imported_if_all_files_were_skipped()
        {
            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() }), "Test Failure"),
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() }), "Test Failure")
                           });

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_tracks_were_imported_but_extra_files_were_not()
        {
            GivenResearcherMatch();

            _trackedDownload.RemoteWork.Works = new List<Work>
            {
                CreateWork(1)
            };

            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic(), Researcher = _researcher })),
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic(), Researcher = _researcher }), "Test Failure")
                           });

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<EntityHistory>());

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_some_tracks_were_not_imported()
        {
            _trackedDownload.RemoteWork.Works = new List<Work>
            {
                CreateWork(1),
                CreateWork(1),
                CreateWork(1)
            };

            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() })),
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() })),
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() }), "Test Failure"),
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() }), "Test Failure"),
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic() }), "Test Failure")
                           });

            var history = Builder<EntityHistory>.CreateListOfSize(2)
                                                  .BuildList();

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(history);

            Mocker.GetMock<ITrackedDownloadAlreadyImported>()
                  .Setup(s => s.IsImported(_trackedDownload, history))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_not_mark_as_imported_if_some_of_episodes_were_not_imported_including_history()
        {
            var works = Builder<Work>.CreateListOfSize(3).BuildList();

            _trackedDownload.RemoteWork.Works = works;

            Mocker.GetMock<IDownloadedWorksImportService>()
                .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                .Returns(new List<ImportResult>
                {
                    new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" })),
                    new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure"),
                    new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv" }), "Test Failure")
                });

            var history = Builder<EntityHistory>.CreateListOfSize(2)
                                                  .BuildList();

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(history);

            Mocker.GetMock<ITrackedDownloadAlreadyImported>()
                  .Setup(s => s.IsImported(It.IsAny<TrackedDownload>(), It.IsAny<List<EntityHistory>>()))
                  .Returns(false);

            Subject.Import(_trackedDownload);

            AssertNotImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_tracks_were_imported()
        {
            _trackedDownload.RemoteWork.Works = new List<Work>
            {
                CreateWork(1)
            };

            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(
                                   new ImportDecision<LocalWork>(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic(), Researcher = _researcher })),

                               new ImportResult(
                                   new ImportDecision<LocalWork>(
                                       new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv".AsOsAgnostic(), Researcher = _researcher }))
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_all_episodes_were_imported_including_history()
        {
            var works = Builder<Work>.CreateListOfSize(2).BuildList();

            _trackedDownload.RemoteWork.Works = works;

            Mocker.GetMock<IDownloadedWorksImportService>()
                .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                .Returns(new List<ImportResult>
                {
                    new ImportResult(
                        new ImportDecision<LocalWork>(
                            new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv", Work = works[0], Researcher = _researcher })),

                    new ImportResult(
                        new ImportDecision<LocalWork>(
                            new LocalWork { Path = @"C:\TestPath\Droned.S01E02.mkv", Work = works[1], Researcher = _researcher }), "Test Failure")
                });

            var history = Builder<EntityHistory>.CreateListOfSize(2)
                .All()
                .With(x => x.EventType = EntityHistoryEventType.WorkFileImported)
                .With(x => x.ResearcherId = 1)
                .BuildList();

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(history);

            Mocker.GetMock<ITrackedDownloadAlreadyImported>()
                  .Setup(s => s.IsImported(It.IsAny<TrackedDownload>(), It.IsAny<List<EntityHistory>>()))
                  .Returns(true);

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        [Test]
        public void should_mark_as_imported_if_the_download_can_be_tracked_using_the_source_seriesid()
        {
            GivenABadlyNamedDownload();

            Mocker.GetMock<IDownloadedWorksImportService>()
                  .Setup(v => v.ProcessPath(It.IsAny<string>(), It.IsAny<ImportMode>(), It.IsAny<Researcher>(), It.IsAny<DownloadClientItem>()))
                  .Returns(new List<ImportResult>
                           {
                               new ImportResult(new ImportDecision<LocalWork>(new LocalWork { Path = @"C:\TestPath\Droned.S01E01.mkv".AsOsAgnostic(), Researcher = _researcher }))
                           });

            Subject.Import(_trackedDownload);

            AssertImported();
        }

        private void AssertNotImported()
        {
            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Never());

            _trackedDownload.State.Should().Be(TrackedDownloadState.ImportFailed);
        }

        private void AssertImported()
        {
            Mocker.GetMock<IDownloadedWorksImportService>()
                .Verify(v => v.ProcessPath(_trackedDownload.DownloadItem.OutputPath.FullPath, ImportMode.Auto, _trackedDownload.RemoteWork.Researcher, _trackedDownload.DownloadItem), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<DownloadCompletedEvent>()), Times.Once());

            _trackedDownload.State.Should().Be(TrackedDownloadState.Imported);
        }
    }
}
