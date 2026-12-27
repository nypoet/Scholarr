using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Queue;
using Scholarr.Core.Test.CustomFormats;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class QueueSpecificationFixture : CoreTest<QueueSpecification>
    {
        private Researcher _researcher;
        private Work _work;
        private RemoteWork _remoteWork;

        private Researcher _otherResearcher;
        private Work _otherWork;

        private ReleaseInfo _releaseInfo;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            _researcher = Builder<Researcher>.CreateNew()
                                     .With(e => e.QualityProfile = new QualityProfile
                                     {
                                         UpgradeAllowed = true,
                                         Items = Qualities.QualityFixture.GetDefaultQualities(),
                                         FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(),
                                         MinFormatScore = 0
                                     })
                                     .Build();

            _work = Builder<Work>.CreateNew()
                                       .With(e => e.ResearcherId = _researcher.Id)
                                       .Build();

            _otherResearcher = Builder<Researcher>.CreateNew()
                                          .With(s => s.Id = 2)
                                          .Build();

            _otherWork = Builder<Work>.CreateNew()
                                            .With(e => e.ResearcherId = _otherResearcher.Id)
                                            .With(e => e.Id = 2)
                                            .Build();

            _releaseInfo = Builder<ReleaseInfo>.CreateNew()
                                   .Build();

            _remoteWork = Builder<RemoteWork>.CreateNew()
                                                   .With(r => r.Researcher = _researcher)
                                                   .With(r => r.Works = new List<Work> { _work })
                                                   .With(r => r.ParsedWorkInfo = new ParsedWorkInfo { Quality = new QualityModel(Quality.MP3) })
                                                   .With(r => r.CustomFormats = new List<CustomFormat>())
                                                   .Build();

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteWork>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());
        }

        private void GivenEmptyQueue()
        {
            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(new List<Queue.Queue>());
        }

        private void GivenQueueFormats(List<CustomFormat> formats)
        {
            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteWork>(), It.IsAny<long>()))
                  .Returns(formats);
        }

        private void GivenQueue(IEnumerable<RemoteWork> remoteWorks, TrackedDownloadState trackedDownloadState = TrackedDownloadState.Downloading)
        {
            var queue = remoteWorks.Select(remoteWork => new Queue.Queue
            {
                RemoteWork = remoteWork,
                TrackedDownloadState = trackedDownloadState
            });

            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(queue.ToList());
        }

        [Test]
        public void should_return_true_when_queue_is_empty()
        {
            GivenEmptyQueue();
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_researcher_doesnt_match()
        {
            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                       .With(r => r.Researcher = _otherResearcher)
                                                       .With(r => r.Works = new List<Work> { _work })
                                                       .With(r => r.Release = _releaseInfo)
                                                       .With(r => r.CustomFormats = new List<CustomFormat>())
                                                       .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_everything_is_the_same()
        {
            _researcher.QualityProfile.Value.Cutoff = Quality.FLAC.Id;

            var remoteWork = Builder<RemoteWork>.CreateNew()
                .With(r => r.Researcher = _researcher)
                .With(r => r.Works = new List<Work> { _work })
                .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                {
                    Quality = new QualityModel(Quality.MP3)
                })
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .With(r => r.Release = _releaseInfo)
                .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_quality_in_queue_is_lower()
        {
            _researcher.QualityProfile.Value.Cutoff = Quality.MP3.Id;

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Researcher = _researcher)
                                                      .With(r => r.Works = new List<Work> { _work })
                                                      .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                      {
                                                          Quality = new QualityModel(Quality.AZW3)
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_work_doesnt_match()
        {
            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Researcher = _researcher)
                                                      .With(r => r.Works = new List<Work> { _otherWork })
                                                      .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                      {
                                                          Quality = new QualityModel(Quality.MP3)
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_qualities_are_the_same_with_higher_custom_format_score()
        {
            _remoteWork.CustomFormats = new List<CustomFormat> { new CustomFormat("My Format", new ReleaseTitleSpecification { Value = "MP3" }) { Id = 1 } };

            var lowFormat = new List<CustomFormat> { new CustomFormat("Bad Format", new ReleaseTitleSpecification { Value = "MP3" }) { Id = 2 } };

            CustomFormatsTestHelpers.GivenCustomFormats(_remoteWork.CustomFormats.First(), lowFormat.First());

            _researcher.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("My Format");

            GivenQueueFormats(lowFormat);

            var remoteWork = Builder<RemoteWork>.CreateNew()
                .With(r => r.Researcher = _researcher)
                .With(r => r.Works = new List<Work> { _work })
                .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                {
                    Quality = new QualityModel(Quality.MP3)
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = lowFormat)
                .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_qualities_are_the_same()
        {
            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Researcher = _researcher)
                                                      .With(r => r.Works = new List<Work> { _work })
                                                      .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                      {
                                                          Quality = new QualityModel(Quality.MP3)
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_in_queue_is_better()
        {
            _researcher.QualityProfile.Value.Cutoff = Quality.FLAC.Id;

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Researcher = _researcher)
                                                      .With(r => r.Works = new List<Work> { _work })
                                                      .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                      {
                                                          Quality = new QualityModel(Quality.MP3)
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_matching_multi_work_is_in_queue()
        {
            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Researcher = _researcher)
                                                      .With(r => r.Works = new List<Work> { _work, _otherWork })
                                                      .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                      {
                                                          Quality = new QualityModel(Quality.MP3)
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_work_has_one_work_in_queue()
        {
            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Researcher = _researcher)
                                                      .With(r => r.Works = new List<Work> { _work })
                                                      .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                      {
                                                          Quality = new QualityModel(Quality.MP3)
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteWork.Works.Add(_otherWork);

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_work_is_already_in_queue()
        {
            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Researcher = _researcher)
                                                      .With(r => r.Works = new List<Work> { _work, _otherWork })
                                                      .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                      {
                                                          Quality = new QualityModel(Quality.MP3)
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteWork.Works.Add(_otherWork);

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_work_has_two_works_in_queue()
        {
            var remoteWorks = Builder<RemoteWork>.CreateListOfSize(2)
                                                       .All()
                                                       .With(r => r.Researcher = _researcher)
                                                       .With(r => r.CustomFormats = new List<CustomFormat>())
                                                       .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                                                       {
                                                           Quality = new QualityModel(Quality.MP3)
                                                       })
                                                       .With(r => r.Release = _releaseInfo)
                                                       .TheFirst(1)
                                                       .With(r => r.Works = new List<Work> { _work })
                                                       .TheNext(1)
                                                       .With(r => r.Works = new List<Work> { _otherWork })
                                                       .Build();

            _remoteWork.Works.Add(_otherWork);
            GivenQueue(remoteWorks);
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_is_better_and_upgrade_allowed_is_false_for_quality_profile()
        {
            _researcher.QualityProfile.Value.Cutoff = Quality.FLAC.Id;
            _researcher.QualityProfile.Value.UpgradeAllowed = false;

            var remoteWork = Builder<RemoteWork>.CreateNew()
                .With(r => r.Researcher = _researcher)
                .With(r => r.Works = new List<Work> { _work })
                .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                {
                    Quality = new QualityModel(Quality.FLAC)
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });
            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_everything_is_the_same_for_failed_pending()
        {
            _researcher.QualityProfile.Value.Cutoff = Quality.FLAC.Id;

            var remoteWork = Builder<RemoteWork>.CreateNew()
                .With(r => r.Researcher = _researcher)
                .With(r => r.Works = new List<Work> { _work })
                .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                {
                    Quality = new QualityModel(Quality.MP3)
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteWork> { remoteWork }, TrackedDownloadState.DownloadFailedPending);

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_same_quality_non_proper_in_queue_and_download_propers_is_do_not_upgrade()
        {
            _remoteWork.ParsedWorkInfo.Quality = new QualityModel(Quality.FLAC, new Revision(2));
            _researcher.QualityProfile.Value.Cutoff = _remoteWork.ParsedWorkInfo.Quality.Quality.Id;

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteWork = Builder<RemoteWork>.CreateNew()
                .With(r => r.Researcher = _researcher)
                .With(r => r.Works = new List<Work> { _work })
                .With(r => r.ParsedWorkInfo = new ParsedWorkInfo
                {
                    Quality = new QualityModel(Quality.FLAC)
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteWork> { remoteWork });

            Subject.IsSatisfiedBy(_remoteWork, null).Accepted.Should().BeFalse();
        }
    }
}
