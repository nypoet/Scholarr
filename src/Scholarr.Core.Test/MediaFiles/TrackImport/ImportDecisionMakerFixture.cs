using System.Collections.Generic;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.History;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.MediaFiles.WorkImport.Aggregation;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles.WorkImport
{
    [TestFixture]
    public class ImportDecisionMakerFixture : FileSystemTest<ImportDecisionMaker>
    {
        private List<IFileInfo> _fileInfos;
        private LocalWork _localTrack;
        private Researcher _researcher;
        private Work _work;
        private WorkVersion _workVersion;
        private QualityModel _quality;

        private IdentificationOverrides _idOverrides;
        private ImportDecisionMakerConfig _idConfig;

        private Mock<IImportDecisionEngineSpecification<LocalWorkVersion>> _workpass1;
        private Mock<IImportDecisionEngineSpecification<LocalWorkVersion>> _workpass2;
        private Mock<IImportDecisionEngineSpecification<LocalWorkVersion>> _workpass3;

        private Mock<IImportDecisionEngineSpecification<LocalWorkVersion>> _workfail1;
        private Mock<IImportDecisionEngineSpecification<LocalWorkVersion>> _workfail2;
        private Mock<IImportDecisionEngineSpecification<LocalWorkVersion>> _workfail3;

        private Mock<IImportDecisionEngineSpecification<LocalWork>> _pass1;
        private Mock<IImportDecisionEngineSpecification<LocalWork>> _pass2;
        private Mock<IImportDecisionEngineSpecification<LocalWork>> _pass3;

        private Mock<IImportDecisionEngineSpecification<LocalWork>> _fail1;
        private Mock<IImportDecisionEngineSpecification<LocalWork>> _fail2;
        private Mock<IImportDecisionEngineSpecification<LocalWork>> _fail3;

        [SetUp]
        public void Setup()
        {
            _workpass1 = new Mock<IImportDecisionEngineSpecification<LocalWorkVersion>>();
            _workpass2 = new Mock<IImportDecisionEngineSpecification<LocalWorkVersion>>();
            _workpass3 = new Mock<IImportDecisionEngineSpecification<LocalWorkVersion>>();

            _workfail1 = new Mock<IImportDecisionEngineSpecification<LocalWorkVersion>>();
            _workfail2 = new Mock<IImportDecisionEngineSpecification<LocalWorkVersion>>();
            _workfail3 = new Mock<IImportDecisionEngineSpecification<LocalWorkVersion>>();

            _pass1 = new Mock<IImportDecisionEngineSpecification<LocalWork>>();
            _pass2 = new Mock<IImportDecisionEngineSpecification<LocalWork>>();
            _pass3 = new Mock<IImportDecisionEngineSpecification<LocalWork>>();

            _fail1 = new Mock<IImportDecisionEngineSpecification<LocalWork>>();
            _fail2 = new Mock<IImportDecisionEngineSpecification<LocalWork>>();
            _fail3 = new Mock<IImportDecisionEngineSpecification<LocalWork>>();

            _workpass1.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Accept());
            _workpass2.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Accept());
            _workpass3.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Accept());

            _workfail1.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Reject("_bookfail1"));
            _workfail2.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Reject("_bookfail2"));
            _workfail3.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Reject("_bookfail3"));

            _pass1.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Accept());
            _pass2.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Accept());
            _pass3.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Accept());

            _fail1.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Reject("_fail1"));
            _fail2.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Reject("_fail2"));
            _fail3.Setup(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>())).Returns(Decision.Reject("_fail3"));

            _researcher = Builder<Researcher>.CreateNew()
                .With(e => e.QualityProfileId = 1)
                .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                .Build();

            _work = Builder<Work>.CreateNew()
                .With(x => x.Researcher = _researcher)
                .Build();

            _workVersion = Builder<WorkVersion>.CreateNew()
                .With(x => x.Work = _work)
                .Build();

            _quality = new QualityModel(Quality.MP3);

            _localTrack = new LocalWork
            {
                Researcher = _researcher,
                Quality = _quality,
                Work = new Work(),
                Path = @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV.avi".AsOsAgnostic()
            };

            _idOverrides = new IdentificationOverrides
            {
                Researcher = _researcher
            };

            _idConfig = new ImportDecisionMakerConfig();

            GivenAudioFiles(new List<string> { @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV.avi".AsOsAgnostic() });

            Mocker.GetMock<IIdentificationService>()
                .Setup(s => s.Identify(It.IsAny<List<LocalWork>>(), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerConfig>()))
                .Returns((List<LocalWork> tracks, IdentificationOverrides idOverrides, ImportDecisionMakerConfig config) =>
                {
                    var ret = new LocalWorkVersion(tracks);
                    ret.WorkVersion = _workVersion;
                    return new List<LocalWorkVersion> { ret };
                });

            Mocker.GetMock<IMediaFileService>()
                .Setup(c => c.FilterUnchangedFiles(It.IsAny<List<IFileInfo>>(), It.IsAny<FilterFilesType>()))
                .Returns((List<IFileInfo> files, FilterFilesType filter) => files);

            Mocker.GetMock<IMetadataTagService>()
                .Setup(s => s.ReadTags(It.IsAny<IFileInfo>()))
                .Returns(new ParsedTrackInfo());

            Mocker.GetMock<IHistoryService>()
                .Setup(x => x.FindByDownloadId(It.IsAny<string>()))
                .Returns(new List<EntityHistory>());

            GivenSpecifications(_workpass1);
        }

        private void GivenSpecifications<T>(params Mock<IImportDecisionEngineSpecification<T>>[] mocks)
        {
            Mocker.SetConstant(mocks.Select(c => c.Object));
        }

        private void GivenAudioFiles(IEnumerable<string> videoFiles)
        {
            foreach (var file in videoFiles)
            {
                FileSystem.AddFile(file, new MockFileData(string.Empty));
            }

            _fileInfos = videoFiles.Select(x => DiskProvider.GetFileInfo(x)).ToList();
        }

        private void GivenAugmentationSuccess()
        {
            Mocker.GetMock<IAugmentingService>()
                  .Setup(s => s.Augment(It.IsAny<LocalWork>(), It.IsAny<bool>()))
                  .Callback<LocalWork, bool>((localTrack, otherFiles) =>
                  {
                      localTrack.Work = _localTrack.Work;
                  });
        }

        [Test]
        public void should_call_all_work_specifications()
        {
            var downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();
            var itemInfo = new ImportDecisionMakerInfo { DownloadClientItem = downloadClientItem };

            GivenAugmentationSuccess();
            GivenSpecifications(_workpass1, _workpass2, _workpass3, _workfail1, _workfail2, _workfail3);

            Subject.GetImportDecisions(_fileInfos, null, itemInfo, _idConfig);

            _workfail1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _workfail2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _workfail3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _workpass1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _workpass2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _workpass3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWorkVersion>(), It.IsAny<DownloadClientItem>()), Times.Once());
        }

        [Test]
        public void should_call_all_track_specifications_if_work_accepted()
        {
            var downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();
            var itemInfo = new ImportDecisionMakerInfo { DownloadClientItem = downloadClientItem };

            GivenAugmentationSuccess();
            GivenSpecifications(_pass1, _pass2, _pass3, _fail1, _fail2, _fail3);

            Subject.GetImportDecisions(_fileInfos, null, itemInfo, _idConfig);

            _fail1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _fail2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _fail3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _pass1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _pass2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Once());
            _pass3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Once());
        }

        [Test]
        public void should_call_no_track_specifications_if_work_rejected()
        {
            var downloadClientItem = Builder<DownloadClientItem>.CreateNew().Build();
            var itemInfo = new ImportDecisionMakerInfo { DownloadClientItem = downloadClientItem };

            GivenAugmentationSuccess();
            GivenSpecifications(_workpass1, _workpass2, _workpass3, _workfail1, _workfail2, _workfail3);
            GivenSpecifications(_pass1, _pass2, _pass3, _fail1, _fail2, _fail3);

            Subject.GetImportDecisions(_fileInfos, null, itemInfo, _idConfig);

            _fail1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Never());
            _fail2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Never());
            _fail3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Never());
            _pass1.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Never());
            _pass2.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Never());
            _pass3.Verify(c => c.IsSatisfiedBy(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()), Times.Never());
        }

        [Test]
        public void should_return_rejected_if_only_work_spec_fails()
        {
            GivenSpecifications(_workfail1);
            GivenSpecifications(_pass1);

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_rejected_if_only_track_spec_fails()
        {
            GivenSpecifications(_workpass1);
            GivenSpecifications(_fail1);

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_rejected_if_one_work_spec_fails()
        {
            GivenSpecifications(_workpass1, _workfail1, _workpass2, _workpass3);
            GivenSpecifications(_pass1, _pass2, _pass3);

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_rejected_if_one_track_spec_fails()
        {
            GivenSpecifications(_workpass1, _workpass2, _workpass3);
            GivenSpecifications(_pass1, _fail1, _pass2, _pass3);

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Single().Approved.Should().BeFalse();
        }

        [Test]
        public void should_return_approved_if_all_specs_pass()
        {
            GivenAugmentationSuccess();
            GivenSpecifications(_workpass1, _workpass2, _workpass3);
            GivenSpecifications(_pass1, _pass2, _pass3);

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Single().Approved.Should().BeTrue();
        }

        [Test]
        public void should_have_same_number_of_rejections_as_specs_that_failed()
        {
            GivenAugmentationSuccess();
            GivenSpecifications(_pass1, _pass2, _pass3, _fail1, _fail2, _fail3);

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);
            result.Single().Rejections.Should().HaveCount(3);
        }

        [Test]
        public void should_not_blowup_the_process_due_to_failed_augment()
        {
            GivenSpecifications(_pass1);

            Mocker.GetMock<IAugmentingService>()
                  .Setup(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<bool>()))
                  .Throws<TestException>();

            GivenAudioFiles(new[]
                {
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic(),
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic(),
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic()
                });

            var decisions = Subject.GetImportDecisions(_fileInfos, _idOverrides, null, _idConfig);

            Mocker.GetMock<IAugmentingService>()
                  .Verify(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<bool>()), Times.Exactly(_fileInfos.Count));

            ExceptionVerification.ExpectedErrors(3);
        }

        [Test]
        public void should_not_throw_if_release_not_identified()
        {
            GivenSpecifications(_pass1);

            GivenAudioFiles(new[]
                {
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic(),
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic(),
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic()
                });

            Mocker.GetMock<IIdentificationService>()
                .Setup(s => s.Identify(It.IsAny<List<LocalWork>>(), It.IsAny<IdentificationOverrides>(), It.IsAny<ImportDecisionMakerConfig>()))
                .Returns((List<LocalWork> tracks, IdentificationOverrides idOverrides, ImportDecisionMakerConfig config) =>
                    {
                        return new List<LocalWorkVersion> { new LocalWorkVersion(tracks) };
                    });

            var decisions = Subject.GetImportDecisions(_fileInfos, _idOverrides, null, _idConfig);

            Mocker.GetMock<IAugmentingService>()
                  .Verify(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<bool>()), Times.Exactly(_fileInfos.Count));

            decisions.Should().HaveCount(3);
            decisions.First().Rejections.Should().NotBeEmpty();
        }

        [Test]
        public void should_not_throw_if_tracks_are_not_found()
        {
            GivenSpecifications(_pass1);

            GivenAudioFiles(new[]
                {
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic(),
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic(),
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic()
                });

            var decisions = Subject.GetImportDecisions(_fileInfos, _idOverrides, null, _idConfig);

            Mocker.GetMock<IAugmentingService>()
                  .Verify(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<bool>()), Times.Exactly(_fileInfos.Count));

            decisions.Should().HaveCount(3);
            decisions.First().Rejections.Should().NotBeEmpty();
        }

        [Test]
        public void should_return_a_decision_when_exception_is_caught()
        {
            Mocker.GetMock<IAugmentingService>()
                  .Setup(c => c.Augment(It.IsAny<LocalWork>(), It.IsAny<bool>()))
                  .Throws<TestException>();

            GivenAudioFiles(new[]
                {
                    @"C:\Test\Unsorted\The.Office.S03E115.DVDRip.XviD-OSiTV".AsOsAgnostic()
                });

            Subject.GetImportDecisions(_fileInfos, _idOverrides, null, _idConfig).Should().HaveCount(1);

            ExceptionVerification.ExpectedErrors(1);
        }

        private void GivenApprovedPdf()
        {
            GivenAudioFiles(new[] { @"C:\Test\Unsorted\Paper.pdf".AsOsAgnostic() });
            GivenAugmentationSuccess();
            GivenSpecifications(_workpass1);
            GivenSpecifications(_pass1);

            Mocker.GetMock<IFirstPageCheck>()
                  .Setup(c => c.Check(It.IsAny<string>(), It.IsAny<Work>()))
                  .Returns("Page 1 names another paper (DOI 10.1000/other)");
        }

        // #65: downloads are checked against the work's first page
        [Test]
        public void a_download_whose_first_page_names_another_paper_should_be_refused()
        {
            GivenApprovedPdf();
            _idConfig.CheckFirstPage = true;

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Single().Rejections.Should().ContainSingle().Which.Should().BeOfType<InvalidFileRejection>()
                  .Which.Reason.Should().Be("Page 1 names another paper (DOI 10.1000/other)");
            Mocker.GetMock<IFirstPageCheck>().Verify(c => c.Check(@"C:\Test\Unsorted\Paper.pdf".AsOsAgnostic(), It.IsAny<Work>()), Times.Once());
        }

        [Test]
        public void manual_import_and_scans_should_not_read_the_first_page()
        {
            GivenApprovedPdf();

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Single().Approved.Should().BeTrue();
            Mocker.GetMock<IFirstPageCheck>().Verify(c => c.Check(It.IsAny<string>(), It.IsAny<Work>()), Times.Never());
        }

        // #65: a file that isn't what its name says is refused before its tags are read
        [Test]
        public void should_refuse_an_invalid_file_without_reading_it()
        {
            GivenAudioFiles(new[] { @"C:\Test\Unsorted\The.Author.Paper.pdf".AsOsAgnostic() });

            Mocker.GetMock<IImportFileValidator>()
                  .Setup(v => v.Check(It.IsAny<IFileInfo>()))
                  .Returns("The file isn't a real PDF file");

            var result = Subject.GetImportDecisions(_fileInfos, null, null, _idConfig);

            result.Should().ContainSingle();
            result.Single().Rejections.Should().ContainSingle().Which.Should().BeOfType<InvalidFileRejection>()
                  .Which.Reason.Should().Be("The file isn't a real PDF file");
            result.Single().Item.Quality.Quality.Should().Be(Quality.Unknown);

            Mocker.GetMock<IMetadataTagService>().Verify(s => s.ReadTags(It.IsAny<IFileInfo>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
