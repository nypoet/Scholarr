using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using FluentValidation.Results;
using Moq;
using Newtonsoft.Json;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Configuration;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.WorkImport;
using Scholarr.Core.MediaFiles.WorkImport.Aggregation;
using Scholarr.Core.MediaFiles.WorkImport.Aggregation.Aggregators;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.MetadataSource.OpenAlex;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Metadata;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.MediaFiles.WorkImport.Identification
{
    [TestFixture]
    [Ignore("Needs a metadata provider; these tests used the live BookInfo service. Restore with recorded provider responses in Phase 1.")]
    public class IdentificationServiceFixture : DbTest
    {
        private ResearcherService _researcherService;
        private AddResearcherService _addResearcherService;
        private RefreshResearcherService _refreshResearcherService;

        private IdentificationService _Subject;

        [SetUp]
        public void SetUp()
        {
            UseRealHttp();

            // Resolve all the parts we need
            Mocker.SetConstant<IResearcherRepository>(Mocker.Resolve<ResearcherRepository>());
            Mocker.SetConstant<IResearcherMetadataRepository>(Mocker.Resolve<ResearcherMetadataRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IImportListExclusionRepository>(Mocker.Resolve<ImportListExclusionRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());

            Mocker.GetMock<IMetadataProfileService>().Setup(x => x.Exists(It.IsAny<int>())).Returns(true);

            _researcherService = Mocker.Resolve<ResearcherService>();
            Mocker.SetConstant<IResearcherService>(_researcherService);
            Mocker.SetConstant<IResearcherMetadataService>(Mocker.Resolve<ResearcherMetadataService>());
            Mocker.SetConstant<IWorkService>(Mocker.Resolve<WorkService>());
            Mocker.SetConstant<IImportListExclusionService>(Mocker.Resolve<ImportListExclusionService>());
            Mocker.SetConstant<IMediaFileService>(Mocker.Resolve<MediaFileService>());

            Mocker.SetConstant<IConfigService>(Mocker.Resolve<IConfigService>());
            Mocker.SetConstant<IProvideResearcherInfo>(Mocker.Resolve<OpenAlexProvider>());
            Mocker.SetConstant<IProvideWorkInfo>(Mocker.Resolve<OpenAlexProvider>());

            _addResearcherService = Mocker.Resolve<AddResearcherService>();

            Mocker.SetConstant<IRefreshWorkService>(Mocker.Resolve<RefreshWorkService>());
            _refreshResearcherService = Mocker.Resolve<RefreshResearcherService>();

            Mocker.GetMock<IAddResearcherValidator>().Setup(x => x.Validate(It.IsAny<Researcher>())).Returns(new ValidationResult());

            Mocker.SetConstant<ITrackGroupingService>(Mocker.Resolve<TrackGroupingService>());
            Mocker.SetConstant<ICandidateService>(Mocker.Resolve<CandidateService>());

            // set up the augmenters
            var aggregators = new List<IAggregate<LocalWorkVersion>>
            {
                Mocker.Resolve<AggregateFilenameInfo>()
            };
            Mocker.SetConstant<IEnumerable<IAggregate<LocalWorkVersion>>>(aggregators);
            Mocker.SetConstant<IAugmentingService>(Mocker.Resolve<AugmentingService>());

            _Subject = Mocker.Resolve<IdentificationService>();
        }

        private void GivenMetadataProfile(MetadataProfile profile)
        {
            Mocker.GetMock<IMetadataProfileService>().Setup(x => x.Get(profile.Id)).Returns(profile);
        }

        private List<Researcher> GivenResearchers(List<ResearcherTestCase> researchers)
        {
            var outp = new List<Researcher>();
            for (var i = 0; i < researchers.Count; i++)
            {
                var meta = researchers[i].MetadataProfile;
                meta.Id = i + 1;
                GivenMetadataProfile(meta);
                outp.Add(GivenResearcher(researchers[i].Researcher, meta.Id));
            }

            return outp;
        }

        private Researcher GivenResearcher(string foreignResearcherId, int metadataProfileId)
        {
            var researcher = _addResearcherService.AddResearcher(new Researcher
            {
                Metadata = new ResearcherMetadata
                {
                    ForeignResearcherId = foreignResearcherId
                },
                Path = @"c:\test".AsOsAgnostic(),
                MetadataProfileId = metadataProfileId
            });

            var command = new RefreshResearcherCommand
            {
                ResearcherId = researcher.Id,
                Trigger = CommandTrigger.Unspecified
            };

            _refreshResearcherService.Execute(command);

            return _researcherService.FindById(foreignResearcherId);
        }

        public static class IdTestCaseFactory
        {
            // for some reason using Directory.GetFiles causes nUnit to error
            private static string[] files =
            {
                "FilesWithMBIds.json",
                "PreferMissingToBadMatch.json",
                "InconsistentTyposInBook.json",
                "SucceedWhenManyBooksHaveSameTitle.json",
                "PenalizeUnknownMedia.json",
                "CorruptFile.json",
                "FilesWithoutTags.json"
            };

            public static IEnumerable TestCases
            {
                get
                {
                    foreach (var file in files)
                    {
                        yield return new TestCaseData(file).SetName($"should_match_tracks_{file.Replace(".json", "")}");
                    }
                }
            }
        }

        // these are slow to run so only do so manually
        [Explicit]
        [TestCaseSource(typeof(IdTestCaseFactory), "TestCases")]
        public void should_match_tracks(string file)
        {
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Identification", file);
            var testcase = JsonConvert.DeserializeObject<IdTestCase>(File.ReadAllText(path));

            var researchers = GivenResearchers(testcase.LibraryResearchers);
            var specifiedResearcher = researchers.SingleOrDefault(x => x.Metadata.Value.ForeignResearcherId == testcase.Researcher);
            var idOverrides = new IdentificationOverrides { Researcher = specifiedResearcher };

            var tracks = testcase.Tracks.Select(x => new LocalWork
            {
                Path = x.Path.AsOsAgnostic(),
                FileTrackInfo = x.FileTrackInfo
            }).ToList();

            var config = new ImportDecisionMakerConfig
            {
                NewDownload = testcase.NewDownload,
                SingleRelease = testcase.SingleRelease,
                IncludeExisting = false
            };

            var result = _Subject.Identify(tracks, idOverrides, config);

            result.Should().HaveCount(testcase.ExpectedMusicBrainzReleaseIds.Count);
        }
    }
}
