using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Organizer
{
    public interface IFilenameSampleService
    {
        SampleResult GetStandardTrackSample(NamingConfig nameSpec);
        SampleResult GetMultiDiscTrackSample(NamingConfig nameSpec);
        string GetResearcherFolderSample(NamingConfig nameSpec);
    }

    public class FileNameSampleService : IFilenameSampleService
    {
        private const string SampleTitle = "Healthcare Blockchain System Using Smart Contracts for Secure Automated Remote Patient Monitoring";

        private readonly IBuildFileNames _buildFileNames;

        private static Researcher _standardResearcher;
        private static Work _standardWork;
        private static WorkVersion _standardWorkVersion;
        private static WorkFile _singleTrackFile;
        private static WorkFile _multiTrackFile;
        private static List<CustomFormat> _customFormats;

        public FileNameSampleService(IBuildFileNames buildFileNames)
        {
            _buildFileNames = buildFileNames;

            // The examples use Thaier S. Hayajneh's most-cited work
            _standardResearcher = new Researcher
            {
                Metadata = new ResearcherMetadata
                {
                    Name = "Thaier S. Hayajneh",
                    NameLastFirst = "Hayajneh, Thaier S."
                }
            };

            var collection = new Collection
            {
                Title = "Collection Title"
            };

            var collectionLink = new CollectionWorkLink
            {
                Position = "1",
                Collection = collection
            };

            _standardWork = new Work
            {
                Title = SampleTitle,
                ForeignWorkId = "W2805383889",
                ReleaseDate = new System.DateTime(2018, 6, 6),
                Doi = "10.1007/s10916-018-0982-x",
                WorkType = "article",
                VenueName = "Journal of Medical Systems",
                WorkAuthors = new List<WorkAuthor> { new () { Position = 1, Name = "Kristen N. Griggs" } },
                Citekey = "griggsHealthcareBlockchainSystem2018",
                Researcher = _standardResearcher,
                ResearcherMetadata = _standardResearcher.Metadata.Value,
                CollectionLinks = new List<CollectionWorkLink> { collectionLink }
            };

            _standardWorkVersion = new WorkVersion
            {
                Title = SampleTitle,
                Work = _standardWork
            };

            _customFormats = new List<CustomFormat>
            {
                new CustomFormat
                {
                    Name = "Surround Sound",
                    IncludeCustomFormatWhenRenaming = true
                },
                new CustomFormat
                {
                    Name = "x264",
                    IncludeCustomFormatWhenRenaming = true
                }
            };

            var mediaInfo = new MediaInfoModel()
            {
                AudioFormat = "Flac Audio",
                AudioChannels = 2,
                AudioBitrate = 875,
                AudioBits = 24,
                AudioSampleRate = 44100
            };

            _singleTrackFile = new WorkFile
            {
                Quality = new QualityModel(Quality.PDF, new Revision(2)),
                Path = "/library/s10916-018-0982-x.pdf",
                SceneName = "s10916-018-0982-x",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                WorkVersion = _standardWorkVersion,
                Part = 1,
                PartCount = 1
            };

            _multiTrackFile = new WorkFile
            {
                Quality = new QualityModel(Quality.PDF, new Revision(2)),
                Path = "/library/s10916-018-0982-x.pdf",
                SceneName = "s10916-018-0982-x",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                WorkVersion = _standardWorkVersion,
                Part = 1,
                PartCount = 2
            };
        }

        public SampleResult GetStandardTrackSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildTrackSample(_standardResearcher, _singleTrackFile, nameSpec),
                Researcher = _standardResearcher,
                Work = _standardWork,
                WorkFile = _singleTrackFile
            };

            return result;
        }

        public SampleResult GetMultiDiscTrackSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildTrackSample(_standardResearcher, _multiTrackFile, nameSpec),
                Researcher = _standardResearcher,
                Work = _standardWork,
                WorkFile = _singleTrackFile
            };

            return result;
        }

        public string GetResearcherFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetResearcherFolder(_standardResearcher, nameSpec);
        }

        private string BuildTrackSample(Researcher researcher, WorkFile workFile, NamingConfig nameSpec)
        {
            try
            {
                return _buildFileNames.BuildWorkFileName(researcher, workFile.WorkVersion.Value, workFile, nameSpec, _customFormats);
            }
            catch (NamingFormatException)
            {
                return string.Empty;
            }
        }
    }
}
