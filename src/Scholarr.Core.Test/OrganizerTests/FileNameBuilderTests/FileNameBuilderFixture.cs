using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Organizer;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class FileNameBuilderFixture : CoreTest<FileNameBuilder>
    {
        private Researcher _researcher;
        private Work _work;
        private WorkVersion _workVersion;
        private WorkFile _trackFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>
                    .CreateNew()
                    .With(s => s.Name = "Linkin Park")
                    .With(s => s.Metadata = new ResearcherMetadata
                    {
                        Disambiguation = "US Rock Band",
                        Name = "Linkin Park"
                    })
                    .Build();

            var collection = Builder<Collection>
                .CreateNew()
                .With(x => x.Title = "Series Title")
                .Build();

            var collectionLink = Builder<CollectionWorkLink>
                .CreateListOfSize(1)
                .All()
                .With(s => s.Position = "1-2")
                .With(s => s.Collection = collection)
                .BuildListOfNew();

            _work = Builder<Work>
                .CreateNew()
                .With(s => s.Title = "Hybrid Theory")
                .With(s => s.ResearcherMetadata = _researcher.Metadata.Value)
                .With(s => s.CollectionLinks = collectionLink)
                .Build();

            _workVersion = Builder<WorkVersion>
                .CreateNew()
                .With(s => s.Title = _work.Title)
                .With(s => s.Disambiguation = "The Best Book")
                .With(s => s.Work = _work)
                .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameWorks = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _trackFile = Builder<WorkFile>.CreateNew()
                .With(e => e.Part = 1)
                .With(e => e.PartCount = 1)
                .With(e => e.Quality = new QualityModel(Quality.MP3))
                .With(e => e.ReleaseGroup = "ScholarrTest")
                .With(e => e.MediaInfo = new Parser.Model.MediaInfoModel
                {
                    AudioBitrate = 320,
                    AudioBits = 16,
                    AudioChannels = 2,
                    AudioFormat = "Flac Audio",
                    AudioSampleRate = 44100
                }).Build();

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProper()
        {
            _trackFile.Quality.Revision.Version = 2;
        }

        private void GivenReal()
        {
            _trackFile.Quality.Revision.Real = 1;
        }

        [Test]
        public void should_replace_Researcher_space_Name()
        {
            _namingConfig.StandardWorkFormat = "{Author Name}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin Park");
        }

        [Test]
        public void should_replace_Researcher_underscore_Name()
        {
            _namingConfig.StandardWorkFormat = "{Author_Name}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin_Park");
        }

        [Test]
        public void should_replace_Researcher_dot_Name()
        {
            _namingConfig.StandardWorkFormat = "{Author.Name}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin.Park");
        }

        [Test]
        public void should_replace_Researcher_dash_Name()
        {
            _namingConfig.StandardWorkFormat = "{Author-Name}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin-Park");
        }

        [Test]
        public void should_replace_ARTIST_NAME_with_all_caps()
        {
            _namingConfig.StandardWorkFormat = "{AUTHOR NAME}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("LINKIN PARK");
        }

        [Test]
        public void should_replace_ARTIST_NAME_with_random_casing_should_keep_original_casing()
        {
            _namingConfig.StandardWorkFormat = "{aUtHoR-nAmE}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(_researcher.Name.Replace(' ', '-'));
        }

        [Test]
        public void should_replace_researcher_name_with_all_lower_case()
        {
            _namingConfig.StandardWorkFormat = "{author name}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("linkin park");
        }

        [Test]
        public void should_cleanup_Researcher_Name()
        {
            _namingConfig.StandardWorkFormat = "{Author.CleanName}";
            _researcher.Name = "Linkin Park (1997)";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin.Park.1997");
        }

        [Test]
        public void should_replace_Researcher_Disambiguation()
        {
            _namingConfig.StandardWorkFormat = "{Author Disambiguation}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("US Rock Band");
        }

        [Test]
        public void should_replace_version_space_Title()
        {
            _namingConfig.StandardWorkFormat = "{Book Title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Hybrid Theory");
        }

        [Test]
        public void should_replace_Work_Disambiguation()
        {
            _namingConfig.StandardWorkFormat = "{Book Disambiguation}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("The Best Book");
        }

        [Test]
        public void should_replace_Work_underscore_Title()
        {
            _namingConfig.StandardWorkFormat = "{Book_Title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Hybrid_Theory");
        }

        [Test]
        public void should_replace_Work_dot_Title()
        {
            _namingConfig.StandardWorkFormat = "{Book.Title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Hybrid.Theory");
        }

        [Test]
        public void should_replace_Work_dash_Title()
        {
            _namingConfig.StandardWorkFormat = "{Book-Title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Hybrid-Theory");
        }

        [Test]
        public void should_replace_ALBUM_TITLE_with_all_caps()
        {
            _namingConfig.StandardWorkFormat = "{BOOK TITLE}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("HYBRID THEORY");
        }

        [Test]
        public void should_replace_ALBUM_TITLE_with_random_casing_should_keep_original_casing()
        {
            _namingConfig.StandardWorkFormat = "{bOoK-tItLE}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(_work.Title.Replace(' ', '-'));
        }

        [Test]
        public void should_replace_work_title_with_all_lower_case()
        {
            _namingConfig.StandardWorkFormat = "{book title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("hybrid theory");
        }

        [Test]
        public void should_cleanup_Work_Title()
        {
            _namingConfig.StandardWorkFormat = "{Author.CleanName}";
            _researcher.Name = "Hybrid Theory (2000)";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Hybrid.Theory.2000");
        }

        [Test]
        public void should_set_series()
        {
            _namingConfig.StandardWorkFormat = "{Book Series}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("Series Title");
        }

        [Test]
        public void should_set_series_number()
        {
            _namingConfig.StandardWorkFormat = "{Book SeriesPosition}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("1-2");
        }

        [Test]
        public void should_set_series_title()
        {
            _namingConfig.StandardWorkFormat = "{Book SeriesTitle}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("Series Title #1-2");
        }

        [Test]
        public void should_set_part_number()
        {
            _namingConfig.StandardWorkFormat = "{(PartNumber)}";
            _trackFile.PartCount = 2;
            _trackFile.Part = 1;

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("(1)");
        }

        [Test]
        public void should_set_part_number_with_prefix()
        {
            _namingConfig.StandardWorkFormat = "{(ptPartNumber)}";
            _trackFile.PartCount = 2;
            _trackFile.Part = 1;

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("(pt1)");
        }

        [Test]
        public void should_set_part_number_with_format()
        {
            _namingConfig.StandardWorkFormat = "{(ptPartNumber:00)}";
            _trackFile.PartCount = 2;
            _trackFile.Part = 1;

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("(pt01)");
        }

        [Test]
        public void should_set_part_number_and_count_with_format()
        {
            _namingConfig.StandardWorkFormat = "{(ptPartNumber:00 of PartCount:00)}";
            _trackFile.PartCount = 2;
            _trackFile.Part = 1;

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("(pt01 of 02)");
        }

        [Test]
        public void should_remove_part_token_for_single_files()
        {
            _namingConfig.StandardWorkFormat = "{(ptPartNumber:00 of PartCount:00)}";
            _trackFile.PartCount = 1;
            _trackFile.Part = 1;

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("");
        }

        [Test]
        public void part_regex_should_not_gobble_others()
        {
            _namingConfig.StandardWorkFormat = "{Book Title}{ (PartNumber)} - {Author Name}";
            _trackFile.Part = 1;
            _trackFile.PartCount = 2;

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                .Should().Be("Hybrid Theory (1) - Linkin Park");
        }

        [Test]
        public void should_replace_quality_title()
        {
            _namingConfig.StandardWorkFormat = "{Quality Title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("MP3");
        }

        [Test]
        public void should_replace_media_info_audio_codec()
        {
            _namingConfig.StandardWorkFormat = "{MediaInfo AudioCodec}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("FLAC");
        }

        [Test]
        public void should_replace_media_info_audio_bitrate()
        {
            _namingConfig.StandardWorkFormat = "{MediaInfo AudioBitRate}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("320 kbps");
        }

        [Test]
        public void should_replace_media_info_audio_channels()
        {
            _namingConfig.StandardWorkFormat = "{MediaInfo AudioChannels}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("2.0");
        }

        [Test]
        public void should_replace_media_info_bits_per_sample()
        {
            _namingConfig.StandardWorkFormat = "{MediaInfo AudioBitsPerSample}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("16bit");
        }

        [Test]
        public void should_replace_media_info_sample_rate()
        {
            _namingConfig.StandardWorkFormat = "{MediaInfo AudioSampleRate}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("44.1kHz");
        }

        [Test]
        public void should_replace_all_contents_in_pattern()
        {
            _namingConfig.StandardWorkFormat = "{Author Name} - {Book Title} - [{Quality Title}]";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin Park - Hybrid Theory - [MP3]");
        }

        [Test]
        public void use_file_name_when_sceneName_is_null()
        {
            _namingConfig.RenameWorks = false;
            _trackFile.Path = "Linkin Park - 06 - Test";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_trackFile.Path));
        }

        [Test]
        public void use_file_name_when_sceneName_is_not_null()
        {
            _namingConfig.RenameWorks = false;
            _trackFile.Path = "Linkin Park - 06 - Test";
            _trackFile.SceneName = "SceneName";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_trackFile.Path));
        }

        [Test]
        public void use_path_when_sceneName_and_relative_path_are_null()
        {
            _namingConfig.RenameWorks = false;
            _trackFile.Path = @"C:\Test\Unsorted\Author - 01 - Test";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_trackFile.Path));
        }

        [Test]
        public void should_should_replace_release_group()
        {
            _namingConfig.StandardWorkFormat = "{Release Group}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(_trackFile.ReleaseGroup);
        }

        [Test]
        public void should_be_able_to_use_original_title()
        {
            _researcher.Name = "Linkin Park";
            _namingConfig.StandardWorkFormat = "{Author Name} - {Original Title}";

            _trackFile.SceneName = "Linkin.Park.Meteora.320-LOL";
            _trackFile.Path = "30 Rock - 01 - Test";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin Park - Linkin.Park.Meteora.320-LOL");
        }

        [Test]
        public void should_replace_double_period_with_single_period()
        {
            _namingConfig.StandardWorkFormat = "{Author.Name}.{Book.Title}";

            Subject.BuildWorkFileName(new Researcher { Name = "In The Woods." }, new WorkVersion { Title = "30 Rock", Work = new Work { ResearcherMetadata = new ResearcherMetadata { Name = "Author" }, CollectionLinks = new List<CollectionWorkLink>() } }, _trackFile)
                   .Should().Be("In.The.Woods.30.Rock");
        }

        [Test]
        public void should_replace_triple_period_with_single_period()
        {
            _namingConfig.StandardWorkFormat = "{Author.Name}.{Book.Title}";

            Subject.BuildWorkFileName(new Researcher { Name = "In The Woods..." }, new WorkVersion { Title = "30 Rock", Work = new Work { ResearcherMetadata = new ResearcherMetadata { Name = "Author" }, CollectionLinks = new List<CollectionWorkLink>() } }, _trackFile)
                   .Should().Be("In.The.Woods.30.Rock");
        }

        [Test]
        public void should_include_affixes_if_value_not_empty()
        {
            _namingConfig.StandardWorkFormat = "{Author.Name}{_Book.Title_}{Quality.Title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin.Park_Hybrid.Theory_MP3");
        }

        [Test]
        public void should_not_include_affixes_if_value_empty()
        {
            _namingConfig.StandardWorkFormat = "{Author.Name}{_Book.Title_}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin.Park_Hybrid.Theory");
        }

        [Test]
        public void should_remove_duplicate_non_word_characters()
        {
            _researcher.Name = "Venture Bros.";
            _namingConfig.StandardWorkFormat = "{Author.Name}.{Book.Title}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Venture.Bros.Hybrid.Theory");
        }

        [Test]
        public void should_use_existing_filename_when_scene_name_is_not_available()
        {
            _namingConfig.RenameWorks = true;
            _namingConfig.StandardWorkFormat = "{Original Title}";

            _trackFile.SceneName = null;
            _trackFile.Path = "existing.file.mkv";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_trackFile.Path));
        }

        [Test]
        public void should_be_able_to_use_only_original_title()
        {
            _researcher.Name = "30 Rock";
            _namingConfig.StandardWorkFormat = "{Original Title}";

            _trackFile.SceneName = "30.Rock.S01E01.xvid-LOL";
            _trackFile.Path = "30 Rock - S01E01 - Test";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("30.Rock.S01E01.xvid-LOL");
        }

        [Test]
        public void should_not_include_quality_proper_when_release_is_not_a_proper()
        {
            _namingConfig.StandardWorkFormat = "{Quality Title} {Quality Proper}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("MP3");
        }

        [Test]
        public void should_not_wrap_proper_in_square_brackets_when_not_a_proper()
        {
            _namingConfig.StandardWorkFormat = "{Author Name} - {Book Title} [{Quality Title}] {[Quality Proper]}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin Park - Hybrid Theory [MP3]");
        }

        [Test]
        public void should_replace_quality_full_with_quality_title_only_when_not_a_proper()
        {
            _namingConfig.StandardWorkFormat = "{Author Name} - {Book Title} [{Quality Full}]";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Linkin Park - Hybrid Theory [MP3]");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_end_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.StandardWorkFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}", separator);

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("MP3");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_middle_when_quality_proper_is_not_included(char separator)
        {
            _namingConfig.StandardWorkFormat = string.Format("{{Quality{0}Title}}{0}{{Quality{0}Proper}}{0}{{Book{0}Title}}", separator);

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(string.Format("MP3{0}Hybrid{0}Theory", separator));
        }

        [Test]
        public void should_be_able_to_use_original_filename()
        {
            _researcher.Name = "30 Rock";
            _namingConfig.StandardWorkFormat = "{Author Name} - {Original Filename}";

            _trackFile.SceneName = "30.Rock.S01E01.xvid-LOL";
            _trackFile.Path = "30 Rock - S01E01 - Test";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("30 Rock - 30 Rock - S01E01 - Test");
        }

        [Test]
        public void should_be_able_to_use_original_filename_only()
        {
            _researcher.Name = "30 Rock";
            _namingConfig.StandardWorkFormat = "{Original Filename}";

            _trackFile.SceneName = "30.Rock.S01E01.xvid-LOL";
            _trackFile.Path = "30 Rock - S01E01 - Test";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("30 Rock - S01E01 - Test");
        }

        [Test]
        public void should_use_Scholarr_as_release_group_when_not_available()
        {
            _trackFile.ReleaseGroup = null;
            _namingConfig.StandardWorkFormat = "{Release Group}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be("Scholarr");
        }

        [TestCase("{Book Title}{-Release Group}", "Hybrid Theory")]
        [TestCase("{Book Title}{ Release Group}", "Hybrid Theory")]
        [TestCase("{Book Title}{ [Release Group]}", "Hybrid Theory")]
        public void should_not_use_Scholarr_as_release_group_if_pattern_has_separator(string pattern, string expectedFileName)
        {
            _trackFile.ReleaseGroup = null;
            _namingConfig.StandardWorkFormat = pattern;

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(expectedFileName);
        }

        [TestCase("0SEC")]
        [TestCase("2HD")]
        [TestCase("IMMERSE")]
        public void should_use_existing_casing_for_release_group(string releaseGroup)
        {
            _trackFile.ReleaseGroup = releaseGroup;
            _namingConfig.StandardWorkFormat = "{Release Group}";

            Subject.BuildWorkFileName(_researcher, _workVersion, _trackFile)
                   .Should().Be(releaseGroup);
        }
    }
}
