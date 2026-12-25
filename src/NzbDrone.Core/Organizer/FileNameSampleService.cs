using System.Collections.Generic;
using NzbDrone.Core.Books;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameSampleService
    {
        SampleResult GetStandardTrackSample(NamingConfig nameSpec);
        SampleResult GetMultiDiscTrackSample(NamingConfig nameSpec);
        string GetAuthorFolderSample(NamingConfig nameSpec);
    }

    public class FileNameSampleService : IFilenameSampleService
    {
        private const string SampleTitle = "Healthcare Blockchain System Using Smart Contracts for Secure Automated Remote Patient Monitoring";

        private readonly IBuildFileNames _buildFileNames;

        private static Author _standardAuthor;
        private static Book _standardBook;
        private static Edition _standardEdition;
        private static BookFile _singleTrackFile;
        private static BookFile _multiTrackFile;
        private static List<CustomFormat> _customFormats;

        public FileNameSampleService(IBuildFileNames buildFileNames)
        {
            _buildFileNames = buildFileNames;

            // The examples use Thaier S. Hayajneh's most-cited work
            _standardAuthor = new Author
            {
                Metadata = new AuthorMetadata
                {
                    Name = "Thaier S. Hayajneh",
                    NameLastFirst = "Hayajneh, Thaier S."
                }
            };

            var series = new Series
            {
                Title = "Collection Title"
            };

            var seriesLink = new SeriesBookLink
            {
                Position = "1",
                Series = series
            };

            _standardBook = new Book
            {
                Title = SampleTitle,
                ForeignBookId = "W2805383889",
                ReleaseDate = new System.DateTime(2018, 6, 6),
                Doi = "10.1007/s10916-018-0982-x",
                WorkType = "article",
                VenueName = "Journal of Medical Systems",
                WorkAuthors = new List<WorkAuthor> { new () { Position = 1, Name = "Kristen N. Griggs" } },
                Citekey = "griggsHealthcareBlockchainSystem2018",
                Author = _standardAuthor,
                AuthorMetadata = _standardAuthor.Metadata.Value,
                SeriesLinks = new List<SeriesBookLink> { seriesLink }
            };

            _standardEdition = new Edition
            {
                Title = SampleTitle,
                Book = _standardBook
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

            _singleTrackFile = new BookFile
            {
                Quality = new QualityModel(Quality.PDF, new Revision(2)),
                Path = "/library/s10916-018-0982-x.pdf",
                SceneName = "s10916-018-0982-x",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                Edition = _standardEdition,
                Part = 1,
                PartCount = 1
            };

            _multiTrackFile = new BookFile
            {
                Quality = new QualityModel(Quality.PDF, new Revision(2)),
                Path = "/library/s10916-018-0982-x.pdf",
                SceneName = "s10916-018-0982-x",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                Edition = _standardEdition,
                Part = 1,
                PartCount = 2
            };
        }

        public SampleResult GetStandardTrackSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildTrackSample(_standardAuthor, _singleTrackFile, nameSpec),
                Author = _standardAuthor,
                Book = _standardBook,
                BookFile = _singleTrackFile
            };

            return result;
        }

        public SampleResult GetMultiDiscTrackSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildTrackSample(_standardAuthor, _multiTrackFile, nameSpec),
                Author = _standardAuthor,
                Book = _standardBook,
                BookFile = _singleTrackFile
            };

            return result;
        }

        public string GetAuthorFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetAuthorFolder(_standardAuthor, nameSpec);
        }

        private string BuildTrackSample(Author author, BookFile bookFile, NamingConfig nameSpec)
        {
            try
            {
                return _buildFileNames.BuildBookFileName(author, bookFile.Edition.Value, bookFile, nameSpec, _customFormats);
            }
            catch (NamingFormatException)
            {
                return string.Empty;
            }
        }
    }
}
