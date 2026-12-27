using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.DecisionEngine.Specifications.RssSync;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class DeletedTrackFileSpecificationFixture : CoreTest<DeletedWorkFileSpecification>
    {
        private RemoteWork _parseResultMulti;
        private RemoteWork _parseResultSingle;
        private WorkFile _firstFile;
        private WorkFile _secondFile;

        [SetUp]
        public void Setup()
        {
            _firstFile =
                new WorkFile
                {
                    Id = 1,
                    Path = "/My.Author.S01E01.mp3",
                    Quality = new QualityModel(Quality.FLAC, new Revision(version: 1)),
                    DateAdded = DateTime.Now,
                    VersionId = 1
                };
            _secondFile =
                new WorkFile
                {
                    Id = 2,
                    Path = "/My.Author.S01E02.mp3",
                    Quality = new QualityModel(Quality.FLAC, new Revision(version: 1)),
                    DateAdded = DateTime.Now,
                    VersionId = 2
                };

            var singleWorkList = new List<Work> { new Work { Id = 1 } };
            var doubleWorkList = new List<Work>
            {
                new Work { Id = 1 },
                new Work { Id = 2 }
            };

            var fakeResearcher = Builder<Researcher>.CreateNew()
                         .With(c => c.QualityProfile = new QualityProfile { Cutoff = Quality.FLAC.Id })
                         .With(c => c.Path = @"C:\Music\My.Author".AsOsAgnostic())
                         .Build();

            _parseResultMulti = new RemoteWork
            {
                Researcher = fakeResearcher,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.MP3, new Revision(version: 2)) },
                Works = doubleWorkList
            };

            _parseResultSingle = new RemoteWork
            {
                Researcher = fakeResearcher,
                ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.MP3, new Revision(version: 2)) },
                Works = singleWorkList
            };

            GivenUnmonitorDeletedTracks(true);
        }

        private void GivenUnmonitorDeletedTracks(bool enabled)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(v => v.AutoUnmonitorPreviouslyDownloadedBooks)
                  .Returns(enabled);
        }

        private void SetupMediaFile(List<WorkFile> files)
        {
            Mocker.GetMock<IMediaFileService>()
                              .Setup(v => v.GetFilesByWork(It.IsAny<int>()))
                              .Returns(files);
        }

        private void WithExistingFile(WorkFile trackFile)
        {
            var path = trackFile.Path;

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(path))
                  .Returns(true);
        }

        [Test]
        public void should_return_true_when_unmonitor_deleted_tracks_is_off()
        {
            GivenUnmonitorDeletedTracks(false);

            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_searching()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, new ResearcherSearchCriteria()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_file_exists()
        {
            WithExistingFile(_firstFile);
            SetupMediaFile(new List<WorkFile> { _firstFile });

            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_file_is_missing()
        {
            SetupMediaFile(new List<WorkFile> { _firstFile });
            Subject.IsSatisfiedBy(_parseResultSingle, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_both_of_multiple_episode_exist()
        {
            WithExistingFile(_firstFile);
            WithExistingFile(_secondFile);
            SetupMediaFile(new List<WorkFile> { _firstFile, _secondFile });

            Subject.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_of_multiple_episode_is_missing()
        {
            WithExistingFile(_firstFile);
            SetupMediaFile(new List<WorkFile> { _firstFile, _secondFile });

            Subject.IsSatisfiedBy(_parseResultMulti, null).Accepted.Should().BeFalse();
        }
    }
}
