using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MediaFiles.TrackFileMovingServiceTests
{
    [TestFixture]
    public class MediaFileServiceFixture : CoreTest<MediaFileService>
    {
        private Work _work;
        private List<WorkFile> _trackFiles;

        [SetUp]
        public void Setup()
        {
            _work = Builder<Work>.CreateNew()
                         .Build();

            _trackFiles = Builder<WorkFile>.CreateListOfSize(3)
                                               .TheFirst(2)
                                               .With(f => f.VersionId = _work.Id)
                                               .TheNext(1)
                                               .With(f => f.VersionId = 0)
                                               .Build().ToList();
        }

        [Test]
        public void should_throw_trackFileDeletedEvent_for_each_mapped_track_on_deletemany()
        {
            Subject.DeleteMany(_trackFiles, DeleteMediaFileReason.Manual);

            VerifyEventPublished<WorkFileDeletedEvent>(Times.Exactly(2));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void files_of_a_deleted_work_should_be_forgotten_or_unmapped(bool deleteFiles)
        {
            _work.WorkFiles = _trackFiles.Take(2).ToList();

            Subject.HandleAsync(new WorkDeletedEvent(_work, deleteFiles, false));

            var ids = _trackFiles.Take(2).Select(f => f.Id);
            Mocker.GetMock<IMediaFileRepository>().Verify(r => r.DeleteMany(It.Is<IEnumerable<int>>(i => i.SequenceEqual(ids))), deleteFiles ? Times.Once() : Times.Never());
            Mocker.GetMock<IMediaFileRepository>().Verify(r => r.UnlinkOrphanedFiles(), Times.Once());
        }

        [Test]
        public void should_throw_trackFileDeletedEvent_for_mapped_track_on_delete()
        {
            Subject.Delete(_trackFiles[0], DeleteMediaFileReason.Manual);

            VerifyEventPublished<WorkFileDeletedEvent>(Times.Once());
        }

        [Test]
        public void should_throw_trackFileAddedEvent_for_each_track_added_on_addmany()
        {
            Subject.AddMany(_trackFiles);

            VerifyEventPublished<WorkFileAddedEvent>(Times.Exactly(3));
        }

        [Test]
        public void should_throw_trackFileAddedEvent_for_track_added()
        {
            Subject.Add(_trackFiles[0]);

            VerifyEventPublished<WorkFileAddedEvent>(Times.Once());
        }
    }
}
