using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Metadata;
using Scholarr.Core.Extras.Metadata.Files;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedMetadataFilesFixture : DbTest<CleanupOrphanedMetadataFiles, MetadataFile>
    {
        [Test]
        public void should_delete_metadata_files_that_dont_have_a_coresponding_researcher()
        {
            var metadataFile = Builder<MetadataFile>.CreateNew()
                                                    .With(m => m.BookFileId = null)
                                                    .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_delete_metadata_files_that_dont_have_a_coresponding_work()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .BuildNew();

            Db.Insert(researcher);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                                                    .With(m => m.AuthorId = researcher.Id)
                                                    .With(m => m.BookFileId = null)
                                                    .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_metadata_files_that_have_a_coresponding_researcher()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .BuildNew();

            Db.Insert(researcher);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                                                    .With(m => m.AuthorId = researcher.Id)
                                                    .With(m => m.BookId = null)
                                                    .With(m => m.BookFileId = null)
                                                    .BuildNew();

            Db.Insert(metadataFile);
            var countMods = AllStoredModels.Count;
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }

        [Test]
        public void should_not_delete_metadata_files_that_have_a_coresponding_work()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .BuildNew();

            var work = Builder<Work>.CreateNew()
                .BuildNew();

            Db.Insert(researcher);
            Db.Insert(work);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                                                    .With(m => m.AuthorId = researcher.Id)
                                                    .With(m => m.BookId = work.Id)
                                                    .With(m => m.BookFileId = null)
                                                    .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }

        [Test]
        public void should_delete_metadata_files_that_dont_have_a_coresponding_track_file()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .BuildNew();

            var work = Builder<Work>.CreateNew()
                .BuildNew();

            Db.Insert(researcher);
            Db.Insert(work);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                                                    .With(m => m.AuthorId = researcher.Id)
                                                    .With(m => m.BookId = work.Id)
                                                    .With(m => m.BookFileId = 10)
                                                    .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_metadata_files_that_have_a_coresponding_track_file()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .BuildNew();

            var work = Builder<Work>.CreateNew()
                                        .BuildNew();

            var trackFile = Builder<WorkFile>.CreateNew()
                                                  .With(h => h.Quality = new QualityModel())
                                                  .BuildNew();

            Db.Insert(researcher);
            Db.Insert(work);
            Db.Insert(trackFile);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                                                    .With(m => m.AuthorId = researcher.Id)
                                                    .With(m => m.BookId = work.Id)
                                                    .With(m => m.BookFileId = trackFile.Id)
                                                    .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
        }

        [Test]
        public void should_delete_work_metadata_files_that_have_workid_of_zero()
        {
            var researcher = Builder<Researcher>.CreateNew()
                .BuildNew();

            Db.Insert(researcher);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                .With(m => m.AuthorId = researcher.Id)
                .With(m => m.Type = MetadataType.BookMetadata)
                .With(m => m.BookId = 0)
                .With(m => m.BookFileId = null)
                .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(0);
        }

        [Test]
        public void should_delete_work_image_files_that_have_workid_of_zero()
        {
            var researcher = Builder<Researcher>.CreateNew()
                .BuildNew();

            Db.Insert(researcher);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                .With(m => m.AuthorId = researcher.Id)
                .With(m => m.Type = MetadataType.BookImage)
                .With(m => m.BookId = 0)
                .With(m => m.BookFileId = null)
                .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(0);
        }

        [Test]
        public void should_delete_track_metadata_files_that_have_trackfileid_of_zero()
        {
            var researcher = Builder<Researcher>.CreateNew()
                                        .BuildNew();

            Db.Insert(researcher);

            var metadataFile = Builder<MetadataFile>.CreateNew()
                                                 .With(m => m.AuthorId = researcher.Id)
                                                 .With(m => m.Type = MetadataType.BookMetadata)
                                                 .With(m => m.BookFileId = 0)
                                                 .BuildNew();

            Db.Insert(metadataFile);
            Subject.Clean();
            AllStoredModels.Should().HaveCount(0);
        }
    }
}
