using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.CustomFormats;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]
    [Ignore("Pending Scholarr fixes")]
    public class UpgradeDiskSpecificationFixture : CoreTest<UpgradeDiskSpecification>
    {
        private RemoteWork _parseResultMulti;
        private RemoteWork _parseResultSingle;
        private WorkFile _firstFile;
        private WorkFile _secondFile;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            _firstFile = new WorkFile { Quality = new QualityModel(Quality.FLAC, new Revision(version: 2)), DateAdded = DateTime.Now };
            _secondFile = new WorkFile { Quality = new QualityModel(Quality.FLAC, new Revision(version: 2)), DateAdded = DateTime.Now };

            var singleWorkList = new List<Work> { new Work { BookFiles = new List<WorkFile>() } };
            var doubleWorkList = new List<Work> { new Work { BookFiles = new List<WorkFile>() }, new Work { BookFiles = new List<WorkFile>() }, new Work { BookFiles = new List<WorkFile>() } };

            var fakeResearcher = Builder<Researcher>.CreateNew()
                         .With(c => c.QualityProfile = new QualityProfile
                         {
                             UpgradeAllowed = true,
                             Cutoff = Quality.MP3.Id,
                             Items = Qualities.QualityFixture.GetDefaultQualities(),
                             FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("None"),
                             MinFormatScore = 0,
                         })
                         .Build();

            Mocker.GetMock<IMediaFileService>()
                  .Setup(c => c.GetFilesByWork(It.IsAny<int>()))
                  .Returns(new List<WorkFile> { _firstFile, _secondFile });

            _parseResultMulti = new RemoteWork
            {
                Researcher = fakeResearcher,
                ParsedBookInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.MP3, new Revision(version: 2)) },
                Books = doubleWorkList,
                CustomFormats = new List<CustomFormat>()
            };

            _parseResultSingle = new RemoteWork
            {
                Researcher = fakeResearcher,
                ParsedBookInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.MP3, new Revision(version: 2)) },
                Books = singleWorkList,
                CustomFormats = new List<CustomFormat>()
            };

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<WorkFile>()))
                  .Returns(new List<CustomFormat>());
        }

        private void WithFirstFileUpgradable()
        {
            _firstFile.Quality = new QualityModel(Quality.MP3);
        }

        private void WithSecondFileUpgradable()
        {
            _secondFile.Quality = new QualityModel(Quality.MP3);
        }

        [Test]
        public void should_return_true_if_work_has_no_existing_file()
        {
            _parseResultSingle.Books.First().BookFiles = new List<WorkFile>();

            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_track_is_missing()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_only_query_db_for_missing_tracks_once()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_single_work_doesnt_exist_on_disk()
        {
            _parseResultSingle.Books = new List<Work>();

            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_upgradable_if_all_files_are_upgradable()
        {
            WithFirstFileUpgradable();
            WithSecondFileUpgradable();
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_be_upgradable_if_qualities_are_the_same()
        {
            _firstFile.Quality = new QualityModel(Quality.MP3);
            _secondFile.Quality = new QualityModel(Quality.MP3);
            _parseResultSingle.ParsedBookInfo.Quality = new QualityModel(Quality.MP3);
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_be_upgradable_if_all_tracks_are_not_upgradable()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_if_some_tracks_are_upgradable_and_none_are_downgrades()
        {
            WithFirstFileUpgradable();
            _parseResultSingle.ParsedBookInfo.Quality = _secondFile.Quality;
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_if_some_tracks_are_upgradable_and_some_are_downgrades()
        {
            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<WorkFile>()))
                  .Returns(new List<CustomFormat>());

            WithFirstFileUpgradable();
            _parseResultSingle.ParsedBookInfo.Quality = new QualityModel(Quality.MP3);
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
        }
    }
}
