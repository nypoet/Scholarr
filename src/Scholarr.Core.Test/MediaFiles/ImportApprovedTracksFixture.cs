using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.RootFolders;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles
{
    [TestFixture]
    public class ImportApprovedTracksFixture : CoreTest<ImportApprovedWorks>
    {
        private List<ImportDecision<LocalWork>> _rejectedDecisions;
        private List<ImportDecision<LocalWork>> _approvedDecisions;

        private DownloadClientItem _downloadClientItem;
        private DownloadClientItemClientInfo _clientInfo;

        [SetUp]
        public void Setup()
        {
            _rejectedDecisions = new List<ImportDecision<LocalWork>>();
            _approvedDecisions = new List<ImportDecision<LocalWork>>();

            var researcher = Builder<Researcher>.CreateNew()
                                        .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\Music\Alien Ant Farm".AsOsAgnostic())
                                        .Build();

            var work = Builder<Work>.CreateNew()
                .With(e => e.Researcher = researcher)
                .Build();

            var workVersion = Builder<WorkVersion>.CreateNew()
                .With(e => e.Work = work)
                .With(e => e.Monitored = true)
                .Build();

            work.Versions = new List<WorkVersion> { workVersion };

            var rootFolder = Builder<RootFolder>.CreateNew()
                .Build();

            _rejectedDecisions.Add(new ImportDecision<LocalWork>(new LocalWork(), new Rejection("Rejected!")));
            _rejectedDecisions.Add(new ImportDecision<LocalWork>(new LocalWork(), new Rejection("Rejected!")));
            _rejectedDecisions.Add(new ImportDecision<LocalWork>(new LocalWork(), new Rejection("Rejected!")));

            _approvedDecisions.Add(new ImportDecision<LocalWork>(
                                       new LocalWork
                                       {
                                           Researcher = researcher,
                                           Work = work,
                                           WorkVersion = workVersion,
                                           Part = 1,
                                           Path = Path.Combine(researcher.Path, "Alien Ant Farm - 01 - Pilot.mp3"),
                                           Quality = new QualityModel(Quality.MP3),
                                           FileTrackInfo = new ParsedTrackInfo
                                           {
                                               ReleaseGroup = "DRONE"
                                           }
                                       }));

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Setup(s => s.UpgradeWorkFile(It.IsAny<WorkFile>(), It.IsAny<LocalWork>(), It.IsAny<bool>()))
                  .Returns(new WorkFileMoveResult());

            _clientInfo = Builder<DownloadClientItemClientInfo>.CreateNew().Build();
            _downloadClientItem = Builder<DownloadClientItem>.CreateNew().With(x => x.DownloadClientInfo = _clientInfo).Build();

            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFilesByWork(It.IsAny<int>()))
                .Returns(new List<WorkFile>());

            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolder(It.IsAny<string>()))
                .Returns(rootFolder);

            Mocker.GetMock<IWorkVersionService>()
                .Setup(s => s.SetMonitored(workVersion))
                .Returns(new List<WorkVersion> { workVersion });
        }

        [Test]
        public void should_not_import_any_if_there_are_no_approved_decisions()
        {
            Subject.Import(_rejectedDecisions, false).Where(i => i.Result == ImportResultType.Imported).Should().BeEmpty();

            Mocker.GetMock<IMediaFileService>().Verify(v => v.Add(It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_import_each_approved()
        {
            Subject.Import(_approvedDecisions, false).Should().HaveCount(1);
        }

        [Test]
        public void a_researcher_added_for_a_file_should_list_only_the_works_there_are_files_of()
        {
            var item = _approvedDecisions.First().Item;
            var inLibrary = item.Researcher;
            item.Researcher = new Researcher { Metadata = new ResearcherMetadata { ForeignResearcherId = "A5059809226", Name = "Thaier S. Hayajneh" } };

            Mocker.GetMock<IAddResearcherService>().Setup(s => s.AddResearcher(It.IsAny<Researcher>(), false)).Returns(inLibrary);
            Mocker.GetMock<IResearcherService>().Setup(s => s.GetResearcher(inLibrary.Id)).Returns(inLibrary);

            Subject.Import(_approvedDecisions, false);

            Mocker.GetMock<IAddResearcherService>().Verify(s => s.AddResearcher(It.Is<Researcher>(r => r.ListWorks == ListWorksTypes.Added), false), Times.Once());
        }

        [Test]
        public void should_only_import_approved()
        {
            var all = new List<ImportDecision<LocalWork>>();
            all.AddRange(_rejectedDecisions);
            all.AddRange(_approvedDecisions);

            var result = Subject.Import(all, false);

            result.Should().HaveCount(all.Count);
            result.Where(i => i.Result == ImportResultType.Imported).Should().HaveCount(_approvedDecisions.Count);
        }

        [Test]
        public void should_only_import_each_track_once()
        {
            var all = new List<ImportDecision<LocalWork>>();
            all.AddRange(_approvedDecisions);
            all.Add(new ImportDecision<LocalWork>(_approvedDecisions.First().Item));

            var result = Subject.Import(all, false);

            result.Where(i => i.Result == ImportResultType.Imported).Should().HaveCount(_approvedDecisions.Count);
        }

        [Test]
        public void should_move_new_downloads()
        {
            Subject.Import(new List<ImportDecision<LocalWork>> { _approvedDecisions.First() }, true);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().Item, false),
                          Times.Once());
        }

        [Test]
        public void should_publish_TrackImportedEvent_for_new_downloads()
        {
            Subject.Import(new List<ImportDecision<LocalWork>> { _approvedDecisions.First() }, true);

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<TrackImportedEvent>()), Times.Once());
        }

        [Test]
        public void should_not_move_existing_files()
        {
            var track = _approvedDecisions.First();
            track.Item.ExistingFile = true;
            Subject.Import(new List<ImportDecision<LocalWork>> { track }, false);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().Item, false),
                          Times.Never());
        }

        [Test]
        public void should_import_higher_quality_files_first()
        {
            var lqDecision = _approvedDecisions.First();
            lqDecision.Item.Quality = new QualityModel(Quality.MOBI);
            lqDecision.Item.Size = 10.Megabytes();

            var hqDecision = new ImportDecision<LocalWork>(
                new LocalWork
                {
                    Researcher = lqDecision.Item.Researcher,
                    Work = lqDecision.Item.Work,
                    WorkVersion = lqDecision.Item.WorkVersion,
                    Part = 1,
                    Path = @"C:\Test\Music\Alien Ant Farm\Alien Ant Farm - 01 - Pilot.mp3".AsOsAgnostic(),
                    Quality = new QualityModel(Quality.AZW3),
                    Size = 1.Megabytes(),
                    FileTrackInfo = new ParsedTrackInfo
                    {
                        ReleaseGroup = "DRONE"
                    }
                });

            var all = new List<ImportDecision<LocalWork>>();
            all.Add(lqDecision);
            all.Add(hqDecision);

            var results = Subject.Import(all, false);

            results.Should().HaveCount(all.Count);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported && d.ImportDecision.Item.Size == hqDecision.Item.Size);
        }

        [Test]
        public void should_import_larger_files_for_same_quality_first()
        {
            var fileDecision = _approvedDecisions.First();
            fileDecision.Item.Size = 1.Gigabytes();

            var sampleDecision = new ImportDecision<LocalWork>(
                new LocalWork
                {
                    Researcher = fileDecision.Item.Researcher,
                    Work = fileDecision.Item.Work,
                    WorkVersion = fileDecision.Item.WorkVersion,
                    Part = 1,
                    Path = @"C:\Test\Music\Alien Ant Farm\Alien Ant Farm - 01 - Pilot.mp3".AsOsAgnostic(),
                    Quality = new QualityModel(Quality.MP3),
                    Size = 80.Megabytes()
                });

            var all = new List<ImportDecision<LocalWork>>();
            all.Add(fileDecision);
            all.Add(sampleDecision);

            var results = Subject.Import(all, false);

            results.Should().HaveCount(all.Count);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported);
            results.Should().ContainSingle(d => d.Result == ImportResultType.Imported && d.ImportDecision.Item.Size == fileDecision.Item.Size);
        }

        [Test]
        public void should_copy_when_cannot_move_files_downloads()
        {
            Subject.Import(new List<ImportDecision<LocalWork>> { _approvedDecisions.First() }, true, new DownloadClientItem { Title = "Alien.Ant.Farm-Truant", CanMoveFiles = false, DownloadClientInfo = _clientInfo });

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().Item, true), Times.Once());
        }

        [Test]
        public void should_use_override_importmode()
        {
            Subject.Import(new List<ImportDecision<LocalWork>> { _approvedDecisions.First() }, true, new DownloadClientItem { Title = "Alien.Ant.Farm-Truant", CanMoveFiles = false, DownloadClientInfo = _clientInfo }, ImportMode.Move);

            Mocker.GetMock<IUpgradeMediaFiles>()
                  .Verify(v => v.UpgradeWorkFile(It.IsAny<WorkFile>(), _approvedDecisions.First().Item, false), Times.Once());
        }

        [Test]
        public void should_delete_existing_trackfiles_with_the_same_path()
        {
            Mocker.GetMock<IMediaFileService>()
                .Setup(s => s.GetFileWithPath(It.IsAny<string>()))
                .Returns(Builder<WorkFile>.CreateNew().Build());

            var track = _approvedDecisions.First();
            track.Item.ExistingFile = true;
            Subject.Import(new List<ImportDecision<LocalWork>> { track }, false);

            Mocker.GetMock<IMediaFileService>()
                .Verify(v => v.Delete(It.IsAny<WorkFile>(), DeleteMediaFileReason.ManualOverride), Times.Once());
        }
    }
}
