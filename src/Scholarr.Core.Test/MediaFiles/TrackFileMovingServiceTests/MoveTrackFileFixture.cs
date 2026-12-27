using System;
using System.IO;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Organizer;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles.TrackFileMovingServiceTests
{
    [TestFixture]
    public class MoveTrackFileFixture : CoreTest<WorkFileMovingService>
    {
        private Researcher _researcher;
        private WorkFile _trackFile;
        private LocalWork _localtrack;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\Music\Author".AsOsAgnostic())
                                     .Build();

            _trackFile = Builder<WorkFile>.CreateNew()
                                               .With(f => f.Path = null)
                                               .With(f => f.Path = Path.Combine(_researcher.Path, @"Book\File.mp3"))
                                               .Build();

            _localtrack = Builder<LocalWork>.CreateNew()
                                                 .With(l => l.Researcher = _researcher)
                                                 .With(l => l.Work = Builder<Work>.CreateNew().Build())
                                                 .Build();

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildWorkFileName(It.IsAny<Researcher>(), It.IsAny<WorkVersion>(), It.IsAny<WorkFile>(), null, null))
                  .Returns("File Name");

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildWorkFilePath(It.IsAny<Researcher>(), It.IsAny<WorkVersion>(), It.IsAny<string>(), It.IsAny<string>()))
                  .Returns(@"C:\Test\Music\Author\Book\File Name.mp3".AsOsAgnostic());

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildWorkPath(It.IsAny<Researcher>()))
                  .Returns(@"C:\Test\Music\Author\Book".AsOsAgnostic());

            var rootFolder = @"C:\Test\Music\".AsOsAgnostic();
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(rootFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);
        }

        [Test]
        public void should_catch_UnauthorizedAccessException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<UnauthorizedAccessException>();

            Subject.MoveWorkFile(_trackFile, _localtrack);
        }

        [Test]
        public void should_catch_InvalidOperationException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<InvalidOperationException>();

            Subject.MoveWorkFile(_trackFile, _localtrack);
        }

        [Test]
        public void should_notify_on_researcher_folder_creation()
        {
            Subject.MoveWorkFile(_trackFile, _localtrack);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<TrackFolderCreatedEvent>(It.Is<TrackFolderCreatedEvent>(p =>
                      p.ResearcherFolder.IsNotNullOrWhiteSpace())), Times.Once());
        }

        [Test]
        public void should_notify_on_work_folder_creation()
        {
            Subject.MoveWorkFile(_trackFile, _localtrack);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<TrackFolderCreatedEvent>(It.Is<TrackFolderCreatedEvent>(p =>
                      p.WorkFolder.IsNotNullOrWhiteSpace())), Times.Once());
        }

        [Test]
        public void should_not_notify_if_researcher_folder_already_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_researcher.Path))
                  .Returns(true);

            Subject.MoveWorkFile(_trackFile, _localtrack);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<TrackFolderCreatedEvent>(It.Is<TrackFolderCreatedEvent>(p =>
                      p.ResearcherFolder.IsNotNullOrWhiteSpace())), Times.Never());
        }
    }
}
