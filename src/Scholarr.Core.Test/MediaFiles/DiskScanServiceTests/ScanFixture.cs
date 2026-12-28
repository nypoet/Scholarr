using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles.DiskScanServiceTests
{
    [TestFixture]
    public class ScanFixture : FileSystemTest<DiskScanService>
    {
        private Researcher _researcher;
        private string _rootFolder;
        private string _otherResearcherFolder;

        [SetUp]
        public void Setup()
        {
            _rootFolder = @"C:\Test\Music".AsOsAgnostic();
            _otherResearcherFolder = @"C:\Test\Music\OtherAuthor".AsOsAgnostic();
            var researcherFolder = @"C:\Test\Music\Author".AsOsAgnostic();

            _researcher = Builder<Researcher>.CreateNew()
                                     .With(s => s.Path = researcherFolder)
                                     .Build();

            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolder(It.IsAny<string>()))
                .Returns(new RootFolder { Path = _rootFolder });

            Mocker.GetMock<IResearcherService>()
                .Setup(s => s.GetResearchers(It.IsAny<List<int>>()))
                .Returns(new List<Researcher>());

            Mocker.GetMock<IMakeImportDecision>()
                .Setup(v => v.GetImportDecisions(It.IsAny<List<IFileInfo>>(), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()))
                .Returns(new List<ImportDecision<LocalWork>>());

            Mocker.GetMock<IMediaFileService>()
                .Setup(v => v.GetFilesByResearcher(It.IsAny<int>()))
                .Returns(new List<WorkFile>());

            Mocker.GetMock<IMediaFileService>()
                .Setup(v => v.GetFilesWithBasePath(It.IsAny<string>()))
                .Returns(new List<WorkFile>());

            Mocker.GetMock<IMediaFileService>()
                .Setup(v => v.FilterUnchangedFiles(It.IsAny<List<IFileInfo>>(), It.IsAny<FilterFilesType>()))
                .Returns((List<IFileInfo> files, FilterFilesType filter) => files);
        }

        private void GivenRootFolder(params string[] subfolders)
        {
            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.FolderExists(_rootFolder))
                .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.GetDirectories(_rootFolder))
                .Returns(subfolders);

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.FolderEmpty(_rootFolder))
                .Returns(subfolders.Empty());

            FileSystem.AddDirectory(_rootFolder);

            foreach (var folder in subfolders)
            {
                Mocker.GetMock<IDiskProvider>()
                    .Setup(s => s.FolderExists(folder))
                    .Returns(true);

                FileSystem.AddDirectory(folder);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_look_for_shared_authors_only_when_adding_researchers(bool addNew)
        {
            GivenResearcherFolder();
            GivenFiles(new[] { Path.Combine(_researcher.Path, "paper.pdf") });

            Subject.Scan(new List<string> { _researcher.Path }, addNewResearchers: addNew);

            Mocker.GetMock<ISharedAuthorService>()
                .Verify(s => s.FileUnderSharedAuthors(It.IsAny<List<ImportDecision<LocalWork>>>(), null), addNew ? Times.Once() : Times.Never());
        }

        [Test]
        public void finding_missing_researchers_should_change_nothing()
        {
            GivenResearcherFolder();
            GivenFiles(new[] { Path.Combine(_researcher.Path, "paper.pdf") });
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns(new List<RootFolder> { new () { Path = _rootFolder } });

            Subject.Execute(new FindMissingResearchersCommand());

            Mocker.GetMock<ISharedAuthorService>().Verify(s => s.Preview(It.IsAny<List<ImportDecision<LocalWork>>>()), Times.Once());
            Mocker.GetMock<IImportApprovedWorks>().VerifyNoOtherCalls();
            Mocker.GetMock<IMediaFileService>().VerifyNoOtherCalls();
            Mocker.GetMock<IMediaFileTableCleanupService>().VerifyNoOtherCalls();
        }

        private void GivenResearcherFolder()
        {
            GivenRootFolder(_researcher.Path);
        }

        private void GivenFiles(IEnumerable<string> files, DateTimeOffset? lastWrite = null)
        {
            if (lastWrite == null)
            {
                TestLogger.Debug("Using default lastWrite");
                lastWrite = new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            }

            foreach (var file in files)
            {
                FileSystem.AddFile(file, new MockFileData(string.Empty) { LastWriteTime = lastWrite.Value });
            }

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.GetFileInfos(It.IsAny<string>(), true))
                .Returns(files.Select(x => DiskProvider.GetFileInfo(x)).ToList());
        }

        private void GivenKnownFiles(IEnumerable<string> files, DateTimeOffset? lastWrite = null)
        {
            if (lastWrite == null)
            {
                TestLogger.Debug("Using default lastWrite");
                lastWrite = new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            }

            Mocker.GetMock<IMediaFileService>()
                .Setup(x => x.GetFilesWithBasePath(_researcher.Path))
                .Returns(files.Select(x => new WorkFile
                {
                    Path = x,
                    Modified = lastWrite.Value.UtcDateTime
                }).ToList());
        }

        [Test]
        public void should_not_scan_if_root_folder_does_not_exist()
        {
            Subject.Scan(new List<string> { _researcher.Path });

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.FolderExists(_researcher.Path), Times.Never());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.IsAny<List<IFileInfo>>(), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Never());
        }

        [Test]
        public void should_not_scan_if_root_folder_is_empty()
        {
            GivenRootFolder();

            Subject.Scan(new List<string> { _researcher.Path });

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.GetFiles(_researcher.Path, true), Times.Never());

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.IsAny<List<IFileInfo>>(), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Never());
        }

        [Test]
        public void should_clean_if_folder_does_not_exist()
        {
            GivenRootFolder(_otherResearcherFolder);

            Subject.Scan(new List<string> { _researcher.Path });

            DiskProvider.FolderExists(_researcher.Path).Should().BeFalse();

            Mocker.GetMock<IMediaFileTableCleanupService>()
                  .Verify(v => v.Clean(It.IsAny<string>(), It.IsAny<List<string>>()), Times.Once());
        }

        [Test]
        public void should_find_files_at_root_of_researcher_folder()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, "file1.mobi"),
                           Path.Combine(_researcher.Path, "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 2), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_not_scan_extras_subfolder()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, "EXTRAS", "file1.mobi"),
                           Path.Combine(_researcher.Path, "Extras", "file2.mobi"),
                           Path.Combine(_researcher.Path, "EXTRAs", "file3.mobi"),
                           Path.Combine(_researcher.Path, "ExTrAs", "file4.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.GetFileInfos(It.IsAny<string>(), It.IsAny<bool>()), Times.Once());

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_not_scan_AppleDouble_subfolder()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, ".AppleDouble", "file1.mobi"),
                           Path.Combine(_researcher.Path, ".appledouble", "file2.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_scan_extras_researcher_and_subfolders()
        {
            _researcher.Path = @"C:\Test\Music\Extras".AsOsAgnostic();

            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, "Extras", "file1.mobi"),
                           Path.Combine(_researcher.Path, ".AppleDouble", "file2.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e02.mobi"),
                           Path.Combine(_researcher.Path, "Season 2", "s02e01.mobi"),
                           Path.Combine(_researcher.Path, "Season 2", "s02e02.mobi"),
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 4), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_scan_files_that_start_with_period()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, "Book 1", ".t01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_not_scan_subfolders_that_start_with_period()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, ".@__thumb", "file1.mobi"),
                           Path.Combine(_researcher.Path, ".@__THUMB", "file2.mobi"),
                           Path.Combine(_researcher.Path, ".hidden", "file2.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_not_scan_subfolder_of_season_folder_that_starts_with_a_period()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, "Season 1", ".@__thumb", "file1.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", ".@__THUMB", "file2.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", ".hidden", "file2.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", ".AppleDouble", "s01e01.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_not_scan_Synology_eaDir()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, "@eaDir", "file1.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_not_scan_thumb_folder()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, ".@__thumb", "file1.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_scan_dotHack_folder()
        {
            _researcher.Path = @"C:\Test\Music\.hack".AsOsAgnostic();

            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, "Season 1", "file1.mobi"),
                           Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 2), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        [Test]
        public void should_exclude_osx_metadata_files()
        {
            GivenResearcherFolder();

            GivenFiles(new List<string>
                       {
                           Path.Combine(_researcher.Path, ".DS_STORE"),
                           Path.Combine(_researcher.Path, "._24 The Status Quo Combustion.mobi"),
                           Path.Combine(_researcher.Path, "24 The Status Quo Combustion.mobi")
                       });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMakeImportDecision>()
                .Verify(v => v.GetImportDecisions(It.Is<List<IFileInfo>>(l => l.Count == 1), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()), Times.Once());
        }

        private void GivenRejections()
        {
            Mocker.GetMock<IMakeImportDecision>()
                .Setup(x => x.GetImportDecisions(It.IsAny<List<IFileInfo>>(), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()))
                .Returns((List<IFileInfo> fileList, IdentificationOverrides idOverrides, ImportDecisionMakerInfo idInfo, ImportDecisionMakerConfig idConfig) =>
                          fileList.Select(x => new LocalWork
                          {
                              Researcher = _researcher,
                              Path = x.FullName,
                              Modified = x.LastWriteTimeUtc,
                              FileTrackInfo = new ParsedTrackInfo()
                          })
                          .Select(x => new ImportDecision<LocalWork>(x, new Rejection("Reject")))
                          .ToList());
        }

        [Test]
        public void should_insert_new_unmatched_files_when_all_new()
        {
            GivenResearcherFolder();

            var files = new List<string>
            {
                Path.Combine(_researcher.Path, "Season 1", "file1.mobi"),
                Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
            };

            GivenFiles(files);
            GivenKnownFiles(new List<string>());
            GivenRejections();

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.AddMany(It.Is<List<WorkFile>>(l => l.Select(t => t.Path).SequenceEqual(files))),
                        Times.Once());
        }

        [Test]
        public void should_insert_new_unmatched_files_when_some_known()
        {
            GivenResearcherFolder();

            var files = new List<string>
            {
                Path.Combine(_researcher.Path, "Season 1", "file1.mobi"),
                Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
            };

            GivenFiles(files);
            GivenKnownFiles(files.GetRange(1, 1));
            GivenRejections();

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.AddMany(It.Is<List<WorkFile>>(l => l.Select(t => t.Path).SequenceEqual(files.GetRange(0, 1)))),
                        Times.Once());
        }

        [Test]
        public void should_not_insert_files_when_all_known()
        {
            GivenResearcherFolder();

            var files = new List<string>
            {
                Path.Combine(_researcher.Path, "Season 1", "file1.mobi"),
                Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
            };

            GivenFiles(files);
            GivenKnownFiles(files);
            GivenRejections();

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.AddMany(It.Is<List<WorkFile>>(l => l.Count == 0)),
                        Times.Once());

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.AddMany(It.Is<List<WorkFile>>(l => l.Count > 0)),
                        Times.Never());
        }

        [Test]
        public void should_not_update_info_for_unchanged_known_files()
        {
            GivenResearcherFolder();

            var files = new List<string>
            {
                Path.Combine(_researcher.Path, "Season 1", "file1.mobi"),
                Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
            };

            GivenFiles(files);
            GivenKnownFiles(files);
            GivenRejections();

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.Update(It.Is<List<WorkFile>>(l => l.Count == 0)),
                        Times.Once());

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.Update(It.Is<List<WorkFile>>(l => l.Count > 0)),
                        Times.Never());
        }

        [Test]
        public void should_update_info_for_changed_known_files()
        {
            GivenResearcherFolder();

            var files = new List<string>
            {
                Path.Combine(_researcher.Path, "Season 1", "file1.mobi"),
                Path.Combine(_researcher.Path, "Season 1", "s01e01.mobi")
            };

            GivenFiles(files, new DateTime(2019, 2, 1));
            GivenKnownFiles(files);
            GivenRejections();

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.Update(It.Is<List<WorkFile>>(l => l.Count == 2)),
                        Times.Once());
        }

        [Test]
        public void should_update_fields_for_updated_files()
        {
            var files = new List<string>
            {
                Path.Combine(_researcher.Path, "Season 1", "file1.mobi"),
            };

            GivenKnownFiles(files);

            FileSystem.AddFile(files[0], new MockFileData("".PadRight(100)) { LastWriteTime = new DateTime(2019, 2, 1) });

            var localTrack = Builder<LocalWork>.CreateNew()
                .With(x => x.Path = files[0])
                .With(x => x.Modified = new DateTime(2019, 2, 1))
                .With(x => x.Size = 100)
                .With(x => x.Quality = new QualityModel(Quality.MOBI))
                .With(x => x.FileTrackInfo = new ParsedTrackInfo
                {
                    MediaInfo = Builder<MediaInfoModel>.CreateNew().Build()
                })
                .Build();

            Mocker.GetMock<IMakeImportDecision>()
                .Setup(x => x.GetImportDecisions(It.IsAny<List<IFileInfo>>(), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerInfo>(), It.IsAny<ImportDecisionMakerConfig>()))
                .Returns(new List<ImportDecision<LocalWork>> { new ImportDecision<LocalWork>(localTrack, new Rejection("Reject")) });

            Subject.Scan(new List<string> { _researcher.Path });

            Mocker.GetMock<IMediaFileService>()
                .Verify(x => x.Update(It.Is<List<WorkFile>>(
                                          l => l.Count == 1  &&
                                          l[0].Path == localTrack.Path &&
                                          l[0].Modified == localTrack.Modified &&
                                          l[0].Size == localTrack.Size &&
                                          l[0].Quality.Equals(localTrack.Quality) &&
                                          l[0].MediaInfo.AudioFormat == localTrack.FileTrackInfo.MediaInfo.AudioFormat)),
                        Times.Once());
        }
    }
}
