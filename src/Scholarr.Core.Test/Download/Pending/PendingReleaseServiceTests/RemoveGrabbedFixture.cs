using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Download.Pending;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemoveGrabbedFixture : CoreTest<PendingReleaseService>
    {
        private DownloadDecision _temporarilyRejected;
        private Researcher _researcher;
        private Work _work;
        private QualityProfile _profile;
        private ReleaseInfo _release;
        private ParsedWorkInfo _parsedWorkInfo;
        private RemoteWork _remoteWork;
        private List<PendingRelease> _heldReleases;

        [SetUp]
        public void Setup()
        {
            _researcher = Builder<Researcher>.CreateNew()
                                     .Build();

            _work = Builder<Work>.CreateNew()
                                       .Build();

            _profile = new QualityProfile
            {
                Name = "Test",
                Cutoff = Quality.MP3.Id,
                Items = new List<QualityProfileQualityItem>
                                   {
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.MP3 },
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.MP3 },
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.FLAC }
                                   },
            };

            _researcher.QualityProfile = new LazyLoaded<QualityProfile>(_profile);

            _release = Builder<ReleaseInfo>.CreateNew().Build();

            _parsedWorkInfo = Builder<ParsedWorkInfo>.CreateNew().Build();
            _parsedWorkInfo.Quality = new QualityModel(Quality.MP3);

            _remoteWork = new RemoteWork();
            _remoteWork.Works = new List<Work> { _work };
            _remoteWork.Researcher = _researcher;
            _remoteWork.ParsedWorkInfo = _parsedWorkInfo;
            _remoteWork.Release = _release;

            _temporarilyRejected = new DownloadDecision(_remoteWork, new Rejection("Temp Rejected", RejectionType.Temporary));

            _heldReleases = new List<PendingRelease>();

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_heldReleases);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.AllByResearcherId(It.IsAny<int>()))
                  .Returns<int>(i => _heldReleases.Where(v => v.ResearcherId == i).ToList());

            Mocker.GetMock<IResearcherService>()
                  .Setup(s => s.GetResearcher(It.IsAny<int>()))
                  .Returns(_researcher);

            Mocker.GetMock<IResearcherService>()
                  .Setup(s => s.GetResearchers(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Researcher> { _researcher });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _researcher, null))
                  .Returns(new List<Work> { _work });

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                  .Setup(s => s.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                  .Returns((List<DownloadDecision> d) => d);
        }

        private void GivenHeldRelease(QualityModel quality)
        {
            var parsedEpisodeInfo = _parsedWorkInfo.JsonClone();
            parsedEpisodeInfo.Quality = quality;

            var heldReleases = Builder<PendingRelease>.CreateListOfSize(1)
                                                   .All()
                                                   .With(h => h.ResearcherId = _researcher.Id)
                                                   .With(h => h.Release = _release.JsonClone())
                                                   .With(h => h.ParsedWorkInfo = parsedEpisodeInfo)
                                                   .Build();

            _heldReleases.AddRange(heldReleases);
        }

        [Test]
        public void should_delete_if_the_grabbed_quality_is_the_same()
        {
            GivenHeldRelease(_parsedWorkInfo.Quality);

            Subject.Handle(new WorkGrabbedEvent(_remoteWork));

            VerifyDelete();
        }

        [Test]
        public void should_delete_if_the_grabbed_quality_is_the_higher()
        {
            GivenHeldRelease(new QualityModel(Quality.MP3));

            Subject.Handle(new WorkGrabbedEvent(_remoteWork));

            VerifyDelete();
        }

        [Test]
        public void should_not_delete_if_the_grabbed_quality_is_the_lower()
        {
            GivenHeldRelease(new QualityModel(Quality.FLAC));

            Subject.Handle(new WorkGrabbedEvent(_remoteWork));

            VerifyNoDelete();
        }

        private void VerifyDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Once());
        }

        private void VerifyNoDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Never());
        }
    }
}
