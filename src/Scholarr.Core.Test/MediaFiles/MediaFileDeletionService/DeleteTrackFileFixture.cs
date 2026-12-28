using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles.MediaFileDeletionService
{
    [TestFixture]
    public class DeleteTrackFileFixture : CoreTest<Core.MediaFiles.MediaFileDeletionService>
    {
        private static readonly string RootFolder = @"C:\Test\Music";
        private Researcher _researcher;
        private WorkFile _trackFile;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>.CreateNew()
                                     .With(s => s.Path = Path.Combine(RootFolder, "Author Name"))
                                     .Build();

            _trackFile = Builder<WorkFile>.CreateNew()
                                               .With(f => f.Path = "/Author Name - Track01")
                                               .Build();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(_researcher.Path))
                  .Returns(RootFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetParentFolder(_trackFile.Path))
                  .Returns(_researcher.Path);
        }

        private void GivenRootFolderExists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(RootFolder))
                  .Returns(true);
        }

        private void GivenRootFolderHasFolders()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(RootFolder))
                  .Returns(new[] { _researcher.Path });
        }

        private void GivenResearcherFolderExists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_researcher.Path))
                  .Returns(true);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_delete_the_files_of_a_deleted_work_only_when_asked(bool deleteFiles)
        {
            var work = new Work { WorkFiles = new List<WorkFile> { _trackFile } };

            Subject.HandleAsync(new WorkDeletedEvent(work, deleteFiles, false));

            Mocker.GetMock<IRecycleBinProvider>().Verify(r => r.DeleteFile(_trackFile.Path, ""), deleteFiles ? Times.Once() : Times.Never());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_forget_the_files_deleted_with_their_researcher(bool deleteFiles)
        {
            GivenResearcherFolderExists();
            var kept = new WorkFile { Id = 8, Path = Path.Combine(_researcher.Path, "kept.pdf") };
            Mocker.GetMock<IResearcherService>().Setup(s => s.AllResearcherPaths()).Returns(new Dictionary<int, string>());
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesWithBasePath(_researcher.Path)).Returns(new List<WorkFile> { _trackFile, kept });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(kept.Path)).Returns(true);

            Subject.HandleAsync(new ResearcherDeletedEvent(_researcher, deleteFiles, false));

            Mocker.GetMock<IRecycleBinProvider>().Verify(r => r.DeleteFolder(_researcher.Path), deleteFiles ? Times.Once() : Times.Never());
            Mocker.GetMock<IMediaFileService>().Verify(s => s.ForgetFiles(It.Is<List<WorkFile>>(f => f.Count == 1 && f[0] == _trackFile)), deleteFiles ? Times.Once() : Times.Never());
        }

        [Test]
        public void should_throw_if_root_folder_does_not_exist()
        {
            Assert.Throws<ScholarrClientException>(() => Subject.DeleteTrackFile(_researcher, _trackFile));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_throw_if_root_folder_is_empty()
        {
            GivenRootFolderExists();
            Assert.Throws<ScholarrClientException>(() => Subject.DeleteTrackFile(_researcher, _trackFile));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_delete_from_db_if_researcher_folder_does_not_exist()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();

            Subject.DeleteTrackFile(_researcher, _trackFile);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_trackFile, DeleteMediaFileReason.Manual), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_trackFile.Path, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_from_db_if_track_file_does_not_exist()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenResearcherFolderExists();

            Subject.DeleteTrackFile(_researcher, _trackFile);

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_trackFile, DeleteMediaFileReason.Manual), Times.Once());
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_trackFile.Path, It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_delete_from_disk_and_db_if_track_file_exists()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenResearcherFolderExists();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_trackFile.Path))
                  .Returns(true);

            Subject.DeleteTrackFile(_researcher, _trackFile);

            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_trackFile.Path, "Author Name"), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_trackFile, DeleteMediaFileReason.Manual), Times.Once());
        }

        [Test]
        public void should_handle_error_deleting_track_file()
        {
            GivenRootFolderExists();
            GivenRootFolderHasFolders();
            GivenResearcherFolderExists();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(_trackFile.Path))
                  .Returns(true);

            Mocker.GetMock<IRecycleBinProvider>()
                  .Setup(s => s.DeleteFile(_trackFile.Path, "Author Name"))
                  .Throws(new IOException());

            Assert.Throws<ScholarrClientException>(() => Subject.DeleteTrackFile(_researcher, _trackFile));

            ExceptionVerification.ExpectedErrors(1);
            Mocker.GetMock<IRecycleBinProvider>().Verify(v => v.DeleteFile(_trackFile.Path, "Author Name"), Times.Once());
            Mocker.GetMock<IMediaFileService>().Verify(v => v.Delete(_trackFile, DeleteMediaFileReason.Manual), Times.Never());
        }
    }
}
