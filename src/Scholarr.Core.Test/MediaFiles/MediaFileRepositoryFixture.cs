using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles
{
    [TestFixture]
    public class MediaFileRepositoryFixture : DbTest<MediaFileRepository, WorkFile>
    {
        private Researcher _researcher;
        private Work _work;
        private WorkVersion _workVersion;

        [SetUp]
        public void Setup()
        {
            var meta = Builder<ResearcherMetadata>.CreateNew()
                .With(a => a.Id = 0)
                .Build();
            Db.Insert(meta);

            _researcher = Builder<Researcher>.CreateNew()
                .With(a => a.ResearcherMetadataId = meta.Id)
                .With(a => a.Id = 0)
                .Build();
            Db.Insert(_researcher);

            _work = Builder<Work>.CreateNew()
                .With(a => a.Id = 0)
                .With(a => a.ResearcherMetadataId = _researcher.ResearcherMetadataId)
                .Build();
            Db.Insert(_work);

            _workVersion = Builder<WorkVersion>.CreateNew()
                .With(a => a.Id = 0)
                .With(a => a.WorkId = _work.Id)
                .Build();
            Db.Insert(_workVersion);

            var files = Builder<WorkFile>.CreateListOfSize(10)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.MP3))
                .TheFirst(5)
                .With(c => c.VersionId = _workVersion.Id)
                .TheRest()
                .With(c => c.VersionId = 0)
                .TheFirst(1)
                .With(c => c.Path = @"C:\Test\Path\Author\somefile1.flac".AsOsAgnostic())
                .TheNext(1)
                .With(c => c.Path = @"C:\Test\Path\Author\somefile2.flac".AsOsAgnostic())
                .BuildListOfNew();
            Db.InsertMany(files);
        }

        [Test]
        public void should_get_every_file_that_has_a_work()
        {
            var linked = Db.All<WorkFile>().Where(f => f.VersionId > 0).Select(f => f.Id).ToList();

            Subject.GetLinkedFiles().Select(f => f.Id).Should().BeEquivalentTo(linked).And.NotBeEmpty();
            Subject.GetLinkedFiles().Should().OnlyContain(f => f.WorkVersion.Value.Work.Value.Id == f.WorkVersion.Value.WorkId && f.Researcher.Value != null);
        }

        [Test]
        public void get_files_by_researcher()
        {
            VerifyData();
            var researcherFiles = Subject.GetFilesByResearcher(_researcher.Id);
            VerifyEagerLoaded(researcherFiles);

            researcherFiles.Should().OnlyContain(c => c.Researcher.Value.Id == _researcher.Id);
        }

        [Test]
        public void get_unmapped_files()
        {
            VerifyData();
            var unmappedfiles = Subject.GetUnmappedFiles();
            VerifyUnmapped(unmappedfiles);

            unmappedfiles.Should().HaveCount(5);
        }

        [TestCase("C:\\Test\\Path")]
        [TestCase("C:\\Test\\Path\\")]
        public void get_files_by_base_path_should_cope_with_trailing_slash(string dir)
        {
            VerifyData();
            var firstReleaseFiles = Subject.GetFilesWithBasePath(dir.AsOsAgnostic());

            firstReleaseFiles.Should().HaveCount(2);
        }

        [TestCase("C:\\Test\\Path")]
        [TestCase("C:\\Test\\Path\\")]
        public void get_files_by_base_path_should_not_get_files_for_partial_path(string dir)
        {
            VerifyData();

            var files = Builder<WorkFile>.CreateListOfSize(2)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Quality = new QualityModel(Quality.MP3))
                .TheFirst(1)
                .With(c => c.Path = @"C:\Test\Path2\Author\somefile1.flac".AsOsAgnostic())
                .TheNext(1)
                .With(c => c.Path = @"C:\Test\Path2\Author\somefile2.flac".AsOsAgnostic())
                .BuildListOfNew();
            Db.InsertMany(files);

            var firstReleaseFiles = Subject.GetFilesWithBasePath(dir.AsOsAgnostic());
            firstReleaseFiles.Should().HaveCount(2);
        }

        [Test]
        public void get_file_by_path()
        {
            VerifyData();
            var file = Subject.GetFileWithPath(@"C:\Test\Path\Author\somefile2.flac".AsOsAgnostic());

            file.Should().NotBeNull();
            file.WorkVersion.IsLoaded.Should().BeTrue();
            file.WorkVersion.Value.Should().NotBeNull();
            file.Researcher.IsLoaded.Should().BeTrue();
            file.Researcher.Value.Should().NotBeNull();
        }

        [Test]
        public void get_files_by_work()
        {
            VerifyData();
            var files = Subject.GetFilesByWork(_work.Id);
            VerifyEagerLoaded(files);

            files.Should().OnlyContain(c => c.VersionId == _work.Id);
        }

        private void VerifyData()
        {
            Db.All<Researcher>().Should().HaveCount(1);
            Db.All<Work>().Should().HaveCount(1);
            Db.All<WorkFile>().Should().HaveCount(10);
        }

        private void VerifyEagerLoaded(List<WorkFile> files)
        {
            foreach (var file in files)
            {
                file.WorkVersion.IsLoaded.Should().BeTrue();
                file.WorkVersion.Value.Should().NotBeNull();
                file.Researcher.IsLoaded.Should().BeTrue();
                file.Researcher.Value.Should().NotBeNull();
                file.Researcher.Value.Metadata.IsLoaded.Should().BeTrue();
                file.Researcher.Value.Metadata.Value.Should().NotBeNull();
            }
        }

        private void VerifyUnmapped(List<WorkFile> files)
        {
            foreach (var file in files)
            {
                file.WorkVersion.IsLoaded.Should().BeFalse();
                file.WorkVersion.Value.Should().BeNull();
                file.Researcher.IsLoaded.Should().BeFalse();
                file.Researcher.Value.Should().BeNull();
            }
        }

        [Test]
        public void files_of_a_deleted_work_should_be_unmapped()
        {
            var kept = Subject.GetUnmappedFiles().Count;

            Subject.UnlinkOrphanedFiles();
            Subject.GetUnmappedFiles().Should().HaveCount(kept);

            Db.Delete(_work);
            Db.All<WorkVersion>().ForEach(v => Db.Delete(v));
            Subject.UnlinkOrphanedFiles();

            Subject.GetUnmappedFiles().Should().HaveCount(10);
        }
    }
}
