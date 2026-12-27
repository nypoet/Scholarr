using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Download.Clients;
using Scholarr.Core.Download.Pending;
using Scholarr.Core.Exceptions;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.Test.Framework;
using Scholarr.Test.Common;

namespace Scholarr.Core.Test.Download.DownloadApprovedReportsTests
{
    [TestFixture]
    public class DownloadApprovedFixture : CoreTest<ProcessDownloadDecisions>
    {
        [SetUp]
        public void SetUp()
        {
            Mocker.GetMock<IPrioritizeDownloadDecision>()
                .Setup(v => v.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                .Returns<List<DownloadDecision>>(v => v);
        }

        private Work GetWork(int id)
        {
            return Builder<Work>.CreateNew()
                            .With(e => e.Id = id)
                            .Build();
        }

        private RemoteWork GetRemoteWork(List<Work> works, QualityModel quality, DownloadProtocol downloadProtocol = DownloadProtocol.Usenet)
        {
            var remoteWork = new RemoteWork();
            remoteWork.ParsedBookInfo = new ParsedWorkInfo();
            remoteWork.ParsedBookInfo.Quality = quality;

            remoteWork.Books = new List<Work>();
            remoteWork.Books.AddRange(works);

            remoteWork.Release = new ReleaseInfo();
            remoteWork.Release.DownloadProtocol = downloadProtocol;
            remoteWork.Release.PublishDate = DateTime.UtcNow;

            remoteWork.Researcher = Builder<Researcher>.CreateNew()
                .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                .Build();

            return remoteWork;
        }

        [Test]
        public async Task should_download_report_if_work_was_not_already_downloaded()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_only_download_work_once()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_not_download_if_any_work_was_already_downloaded()
        {
            var remoteWork1 = GetRemoteWork(
                                                    new List<Work> { GetWork(1) },
                                                    new QualityModel(Quality.MP3));

            var remoteWork2 = GetRemoteWork(
                                                    new List<Work> { GetWork(1), GetWork(2) },
                                                    new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_return_downloaded_reports()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(1);
        }

        [Test]
        public async Task should_return_all_downloaded_reports()
        {
            var remoteWork1 = GetRemoteWork(
                                                    new List<Work> { GetWork(1) },
                                                    new QualityModel(Quality.MP3));

            var remoteWork2 = GetRemoteWork(
                                                    new List<Work> { GetWork(2) },
                                                    new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(2);
        }

        [Test]
        public async Task should_only_return_downloaded_reports()
        {
            var remoteWork1 = GetRemoteWork(
                                                    new List<Work> { GetWork(1) },
                                                    new QualityModel(Quality.MP3));

            var remoteWork2 = GetRemoteWork(
                                                    new List<Work> { GetWork(2) },
                                                    new QualityModel(Quality.MP3));

            var remoteWork3 = GetRemoteWork(
                                                    new List<Work> { GetWork(2) },
                                                    new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork1));
            decisions.Add(new DownloadDecision(remoteWork2));
            decisions.Add(new DownloadDecision(remoteWork3));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().HaveCount(2);
        }

        [Test]
        public async Task should_not_add_to_downloaded_list_when_download_fails()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.IsAny<RemoteWork>(), null)).Throws(new Exception());

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().BeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_return_an_empty_list_when_none_are_appproved()
        {
            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(new RemoteWork(), new Rejection("Failure!")));
            decisions.Add(new DownloadDecision(new RemoteWork(), new Rejection("Failure!")));

            Subject.GetQualifiedReports(decisions).Should().BeEmpty();
        }

        [Test]
        public async Task should_not_grab_if_pending()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork, new Rejection("Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Never());
        }

        [Test]
        public async Task should_not_add_to_pending_if_work_was_grabbed()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork, new Rejection("Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IPendingReleaseService>().Verify(v => v.AddMany(It.IsAny<List<Tuple<DownloadDecision, PendingReleaseReason>>>()), Times.Never());
        }

        [Test]
        public async Task should_add_to_pending_even_if_already_added_to_pending()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork, new Rejection("Failure!", RejectionType.Temporary)));
            decisions.Add(new DownloadDecision(remoteWork, new Rejection("Failure!", RejectionType.Temporary)));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IPendingReleaseService>().Verify(v => v.AddMany(It.IsAny<List<Tuple<DownloadDecision, PendingReleaseReason>>>()), Times.Once());
        }

        [Test]
        public async Task should_add_to_failed_if_already_failed_for_that_protocol()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.IsAny<RemoteWork>(), null))
                  .Throws(new DownloadClientUnavailableException("Download client failed"));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.IsAny<RemoteWork>(), null), Times.Once());
        }

        [Test]
        public async Task should_not_add_to_failed_if_failed_for_a_different_protocol()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3), DownloadProtocol.Usenet);
            var remoteWork2 = GetRemoteWork(works, new QualityModel(Quality.MP3), DownloadProtocol.Torrent);

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));
            decisions.Add(new DownloadDecision(remoteWork2));

            Mocker.GetMock<IDownloadService>().Setup(s => s.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == DownloadProtocol.Usenet), null))
                  .Throws(new DownloadClientUnavailableException("Download client failed"));

            await Subject.ProcessDecisions(decisions);
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == DownloadProtocol.Usenet), null), Times.Once());
            Mocker.GetMock<IDownloadService>().Verify(v => v.DownloadReport(It.Is<RemoteWork>(r => r.Release.DownloadProtocol == DownloadProtocol.Torrent), null), Times.Once());
        }

        [Test]
        public async Task should_add_to_rejected_if_release_unavailable_on_indexer()
        {
            var works = new List<Work> { GetWork(1) };
            var remoteWork = GetRemoteWork(works, new QualityModel(Quality.MP3));

            var decisions = new List<DownloadDecision>();
            decisions.Add(new DownloadDecision(remoteWork));

            Mocker.GetMock<IDownloadService>()
                  .Setup(s => s.DownloadReport(It.IsAny<RemoteWork>(), null))
                  .Throws(new ReleaseUnavailableException(remoteWork.Release, "That 404 Error is not just a Quirk"));

            var result = await Subject.ProcessDecisions(decisions);

            result.Grabbed.Should().BeEmpty();
            result.Rejected.Should().NotBeEmpty();

            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
