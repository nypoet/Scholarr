using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.MusicTests
{
    // #62: a copy that is no longer listed keeps no files
    [TestFixture]
    public class RefreshWorkVersionServiceFixture : CoreTest<RefreshWorkVersionService>
    {
        private static WorkVersion Version(int id, string key, string landing, bool monitored = false) => new ()
        {
            Id = id,
            ForeignVersionId = key,
            Monitored = monitored,
            Links = landing == null ? new List<Links>() : new List<Links> { new () { Url = landing, Name = "Host" } }
        };

        private List<WorkFile> _files;

        [SetUp]
        public void Setup()
        {
            _files = new List<WorkFile>();
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorkVersion(It.IsAny<int>()))
                .Returns((int id) => _files.Where(f => f.VersionId == id).ToList());
        }

        private void Refresh(List<WorkVersion> add, List<WorkVersion> delete, List<WorkVersion> upToDate)
        {
            Subject.RefreshWorkVersionInfo(add, new List<WorkVersion>(), new List<Tuple<WorkVersion, WorkVersion>>(), delete, upToDate, add.Concat(upToDate).ToList(), false);
        }

        [Test]
        public void should_move_files_to_the_copy_with_the_same_landing_page()
        {
            var old = Version(1, "W1", "https://doi.org/10.1/x", true);
            _files.Add(new WorkFile { Id = 10, VersionId = 1 });

            Refresh(new List<WorkVersion> { Version(2, "W1:S1", "https://doi.org/10.1/x"), Version(3, "W1:S2", "https://repo.example/1", true) }, new List<WorkVersion> { old }, new List<WorkVersion>());

            _files.Single().VersionId.Should().Be(2);
            Mocker.GetMock<IMediaFileService>().Verify(s => s.Update(It.Is<List<WorkFile>>(l => l.Count == 1)), Times.Once());
            Mocker.GetMock<IWorkVersionService>().Verify(s => s.DeleteMany(It.Is<List<WorkVersion>>(l => l.Single() == old)));
        }

        [Test]
        public void should_move_files_to_the_monitored_copy_otherwise()
        {
            _files.Add(new WorkFile { Id = 10, VersionId = 1 });
            _files.Add(new WorkFile { Id = 11, VersionId = 1 });

            Refresh(new List<WorkVersion>(), new List<WorkVersion> { Version(1, "W1:S9", "https://gone.example/1") }, new List<WorkVersion> { Version(2, "W1:S1", "https://doi.org/10.1/x"), Version(3, "W1:S2", null, true) });

            _files.Should().OnlyContain(f => f.VersionId == 3);
        }

        [Test]
        public void should_not_touch_files_when_nothing_is_deleted_or_nothing_remains()
        {
            _files.Add(new WorkFile { Id = 10, VersionId = 1 });

            Refresh(new List<WorkVersion>(), new List<WorkVersion>(), new List<WorkVersion> { Version(1, "W1:S1", null, true) });
            Refresh(new List<WorkVersion>(), new List<WorkVersion> { Version(1, "W1:S1", null, true) }, new List<WorkVersion>());

            _files.Single().VersionId.Should().Be(1);
            Mocker.GetMock<IMediaFileService>().Verify(s => s.Update(It.IsAny<List<WorkFile>>()), Times.Never());
        }

        // OpenAlex does not know the arXiv version, so a refresh keeps what the arXiv job found
        [Test]
        public void should_keep_the_arxiv_version_through_an_openalex_refresh()
        {
            var local = new WorkVersion { ArxivVersion = 3, PdfUrl = "https://arxiv.org/pdf/2601.00001v3", VersionType = VersionType.Preprint, ReleaseDate = new DateTime(2026, 6, 1, 16, 30, 0) };
            local.UseMetadataFrom(new WorkVersion { PdfUrl = "https://arxiv.org/pdf/2601.00001", VersionType = VersionType.Preprint, IsOpenAccess = true, License = "cc-by", ReleaseDate = new DateTime(2026, 1, 5) });

            local.ArxivVersion.Should().Be(3);
            local.ReleaseDate.Should().Be(new DateTime(2026, 6, 1, 16, 30, 0));
            local.PdfUrl.Should().Be("https://arxiv.org/pdf/2601.00001v3");
            local.IsOpenAccess.Should().BeTrue();
            local.License.Should().Be("cc-by");

            var other = new WorkVersion { PdfUrl = "https://old.example/1.pdf" };
            other.UseMetadataFrom(new WorkVersion { PdfUrl = "https://new.example/1.pdf", VersionType = VersionType.Published });

            other.PdfUrl.Should().Be("https://new.example/1.pdf");
            other.VersionType.Should().Be(VersionType.Published);
        }
    }
}
