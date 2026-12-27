using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Delay;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class PrioritizeDownloadDecisionFixture : CoreTest<DownloadDecisionPriorizationService>
    {
        [SetUp]
        public void Setup()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);
        }

        private Work GivenWork(int id)
        {
            return Builder<Work>.CreateNew()
                            .With(e => e.Id = id)
                            .Build();
        }

        private RemoteWork GivenRemoteWork(List<Work> works, QualityModel quality, int age = 0, long size = 0, DownloadProtocol downloadProtocol = DownloadProtocol.Usenet, int indexerPriority = 25)
        {
            var remoteWork = new RemoteWork();
            remoteWork.ParsedBookInfo = new ParsedWorkInfo();
            remoteWork.ParsedBookInfo.Quality = quality;

            remoteWork.Books = new List<Work>();
            remoteWork.Books.AddRange(works);

            remoteWork.Release = new ReleaseInfo();
            remoteWork.Release.PublishDate = DateTime.Now.AddDays(-age);
            remoteWork.Release.Size = size;
            remoteWork.Release.DownloadProtocol = downloadProtocol;
            remoteWork.Release.IndexerPriority = indexerPriority;

            remoteWork.Researcher = Builder<Researcher>.CreateNew()
                                                .With(e => e.QualityProfile = new QualityProfile
                                                {
                                                    Items = Qualities.QualityFixture.GetDefaultQualities()
                                                }).Build();

            remoteWork.DownloadAllowed = true;

            return remoteWork;
        }

        private void GivenPreferredDownloadProtocol(DownloadProtocol downloadProtocol)
        {
            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(new DelayProfile
                  {
                      PreferredProtocol = downloadProtocol
                  });
        }

        [Test]
        public void should_put_reals_before_non_reals()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3, new Revision(version: 1, real: 0)));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3, new Revision(version: 1, real: 1)));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Revision.Real.Should().Be(1);
        }

        [Test]
        public void should_put_propers_before_non_propers()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3, new Revision(version: 1)));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3, new Revision(version: 2)));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_put_higher_quality_before_lower()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Quality.Should().Be(Quality.MP3);
        }

        [Test]
        public void should_order_by_age_then_largest_rounded_to_200mb()
        {
            var remoteWorkSd = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), size: 100.Megabytes(), age: 1);
            var remoteWorkHdSmallOld = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), size: 1200.Megabytes(), age: 1000);
            var remoteWorkSmallYoung = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), size: 1250.Megabytes(), age: 10);
            var remoteWorkHdLargeYoung = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), size: 3000.Megabytes(), age: 1);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWorkSd));
            decisions.Add(new DownloadDecision(remoteWorkHdSmallOld));
            decisions.Add(new DownloadDecision(remoteWorkSmallYoung));
            decisions.Add(new DownloadDecision(remoteWorkHdLargeYoung));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Should().Be(remoteWorkHdLargeYoung);
        }

        [Test]
        public void should_order_by_youngest()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), age: 10);
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), age: 5);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Should().Be(remoteWork2);
        }

        [Test]
        public void should_not_throw_if_no_works_are_found()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), size: 500.Megabytes());
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), size: 500.Megabytes());

            remoteWork1.Books = new List<Work>();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            Subject.PrioritizeDecisions(decisions);
        }

        [Test]
        public void should_put_usenet_above_torrent_when_usenet_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Usenet);

            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), downloadProtocol: DownloadProtocol.Torrent);
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Release.DownloadProtocol.Should().Be(DownloadProtocol.Usenet);
        }

        [Test]
        public void should_put_torrent_above_usenet_when_torrent_is_preferred()
        {
            GivenPreferredDownloadProtocol(DownloadProtocol.Torrent);

            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), downloadProtocol: DownloadProtocol.Torrent);
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3), downloadProtocol: DownloadProtocol.Usenet);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Release.DownloadProtocol.Should().Be(DownloadProtocol.Torrent);
        }

        [Test]
        public void should_prefer_discography_pack_above_single_work()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1), GivenWork(2) }, new QualityModel(Quality.FLAC));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC));

            remoteWork1.ParsedBookInfo.Discography = true;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Discography.Should().BeTrue();
        }

        [Test]
        public void should_prefer_quality_over_discography_pack()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1), GivenWork(2) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC));

            remoteWork1.ParsedBookInfo.Discography = true;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Discography.Should().BeFalse();
        }

        [Test]
        public void should_prefer_single_work_over_multi_work()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1), GivenWork(2) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Books.Count.Should().Be(remoteWork2.Books.Count);
        }

        [Test]
        public void should_prefer_releases_with_more_seeders()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 100;

            remoteWork1.Release = torrentInfo1;
            remoteWork2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteWork.Release).Seeders.Should().Be(torrentInfo2.Seeders);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_given_equal_number_of_seeds()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 10;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Peers = 100;

            remoteWork1.Release = torrentInfo1;
            remoteWork2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteWork.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_releases_with_more_peers_no_seeds()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.Size = 0;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 0;
            torrentInfo1.Peers = 10;

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 0;
            torrentInfo2.Peers = 100;

            remoteWork1.Release = torrentInfo1;
            remoteWork2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteWork.Release).Peers.Should().Be(torrentInfo2.Peers);
        }

        [Test]
        public void should_prefer_first_release_if_peers_and_size_are_too_similar()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 1000;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteWork1.Release = torrentInfo1;
            remoteWork2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteWork.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_prefer_first_release_if_age_and_size_are_too_similar()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            remoteWork1.Release.PublishDate = DateTime.UtcNow.AddDays(-100);
            remoteWork1.Release.Size = 200.Megabytes();

            remoteWork2.Release.PublishDate = DateTime.UtcNow.AddDays(-150);
            remoteWork2.Release.Size = 250.Megabytes();

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Release.Should().Be(remoteWork1.Release);
        }

        [Test]
        public void should_prefer_quality_over_the_number_of_peers()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.AZW3));

            var torrentInfo1 = new TorrentInfo();
            torrentInfo1.PublishDate = DateTime.Now;
            torrentInfo1.DownloadProtocol = DownloadProtocol.Torrent;
            torrentInfo1.Seeders = 100;
            torrentInfo1.Peers = 10;
            torrentInfo1.Size = 200.Megabytes();

            var torrentInfo2 = torrentInfo1.JsonClone();
            torrentInfo2.Seeders = 1100;
            torrentInfo2.Peers = 10;
            torrentInfo1.Size = 250.Megabytes();

            remoteWork1.Release = torrentInfo1;
            remoteWork2.Release = torrentInfo2;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            ((TorrentInfo)qualifiedReports.First().RemoteWork.Release).Should().Be(torrentInfo1);
        }

        [Test]
        public void should_put_higher_quality_before_lower_always()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Quality.Should().Be(Quality.MP3);
        }

        [Test]
        public void should_prefer_higher_score_over_lower_score()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC));

            remoteWork1.CustomFormatScore = 10;
            remoteWork2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_prefer_and_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(1)));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(2)));

            remoteWork1.CustomFormatScore = 10;
            remoteWork2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_proper_over_score_when_download_propers_is_do_not_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(1)));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(2)));

            remoteWork1.CustomFormatScore = 10;
            remoteWork2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Revision.Version.Should().Be(2);
        }

        [Test]
        public void should_prefer_score_over_proper_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(1)));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(2)));

            remoteWork1.CustomFormatScore = 10;
            remoteWork2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Quality.Should().Be(Quality.FLAC);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteWork.CustomFormatScore.Should().Be(10);
        }

        [Test]
        public void sort_download_decisions_based_on_indexer_priority()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.AZW3, new Revision(1)), indexerPriority: 25);
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.AZW3, new Revision(1)), indexerPriority: 50);
            var remoteWork3 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.AZW3, new Revision(1)), indexerPriority: 1);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteWork1), new DownloadDecision(remoteWork2), new DownloadDecision(remoteWork3) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Should().Be(remoteWork3);
            qualifiedReports.Skip(1).First().RemoteWork.Should().Be(remoteWork1);
            qualifiedReports.Last().RemoteWork.Should().Be(remoteWork2);
        }

        [Test]
        public void ensure_download_decisions_indexer_priority_is_not_perfered_over_quality()
        {
            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.EPUB, new Revision(1)), indexerPriority: 25);
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.AZW3, new Revision(1)), indexerPriority: 50);
            var remoteWork3 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.PDF, new Revision(1)), indexerPriority: 1);
            var remoteWork4 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.AZW3, new Revision(1)), indexerPriority: 25);

            var decisions = new List<DownloadDecision>();
            decisions.AddRange(new[] { new DownloadDecision(remoteWork1), new DownloadDecision(remoteWork2), new DownloadDecision(remoteWork3), new DownloadDecision(remoteWork4) });

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);
            qualifiedReports.First().RemoteWork.Should().Be(remoteWork4);
            qualifiedReports.Skip(1).First().RemoteWork.Should().Be(remoteWork2);
            qualifiedReports.Skip(2).First().RemoteWork.Should().Be(remoteWork1);
            qualifiedReports.Last().RemoteWork.Should().Be(remoteWork3);
        }

        [Test]
        public void should_prefer_score_over_real_when_download_propers_is_do_not_prefer()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            var remoteWork1 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(1, 0)));
            var remoteWork2 = GivenRemoteWork(new List<Work> { GivenWork(1) }, new QualityModel(Quality.FLAC, new Revision(1, 1)));

            remoteWork1.CustomFormatScore = 10;
            remoteWork2.CustomFormatScore = 0;

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var qualifiedReports = Subject.PrioritizeDecisions(decisions);

            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Quality.Should().Be(Quality.FLAC);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Revision.Version.Should().Be(1);
            qualifiedReports.First().RemoteWork.ParsedBookInfo.Quality.Revision.Real.Should().Be(0);
            qualifiedReports.First().RemoteWork.CustomFormatScore.Should().Be(10);
        }
    }
}
