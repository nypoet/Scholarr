using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Datastore;
using Scholarr.Core.Download;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.History;
using Scholarr.Core.Indexers;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadServiceFixture : CoreTest<TrackedDownloadService>
    {
        private void GivenDownloadHistory()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns(new List<EntityHistory>()
                {
                    new EntityHistory()
                    {
                         DownloadId = "35238",
                         SourceTitle = "Audio Author - Audio Book [2018 - FLAC]",
                         ResearcherId = 5,
                         WorkId = 4,
                    }
                });
        }

        [Test]
        public void should_track_downloads_using_the_source_title_if_it_cannot_be_found_using_the_download_title()
        {
            GivenDownloadHistory();

            var remoteWork = new RemoteWork
            {
                Researcher = new Researcher() { Id = 5 },
                Works = new List<Work> { new Work { Id = 4 } },
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    WorkTitle = "Audio Book",
                    ResearcherName = "Audio Author"
                }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.WorkTitle == "Audio Book" && i.ResearcherName == "Audio Author"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteWork);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "The torrent release folder",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteWork.Should().NotBeNull();
            trackedDownload.RemoteWork.Researcher.Should().NotBeNull();
            trackedDownload.RemoteWork.Researcher.Id.Should().Be(5);

            // Its work moves to another researcher while it downloads (#93)
            Subject.Handle(new WorksHandedOverEvent(new List<Work> { new Work { Id = 4 } }, remoteWork.Researcher, new Researcher { Id = 6 }));
            trackedDownload.RemoteWork.Researcher.Id.Should().Be(6);
            trackedDownload.RemoteWork.Works.First().Id.Should().Be(4);
        }

        [Test]
        public void should_unmap_tracked_download_if_work_deleted()
        {
            GivenDownloadHistory();

            var remoteWork = new RemoteWork
            {
                Researcher = new Researcher() { Id = 5 },
                Works = new List<Work> { new Work { Id = 4 } },
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    WorkTitle = "Audio Book",
                    ResearcherName = "Audio Author"
                }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.WorkTitle == "Audio Book" && i.ResearcherName == "Audio Author"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteWork);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "Audio Author - Audio Book [2018 - FLAC]",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            // get a tracked download in place
            var trackedDownload = Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            // simulate deletion - work no longer maps
            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedWorkInfo>(i => i.WorkTitle == "Audio Book" && i.ResearcherName == "Audio Author"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                .Returns(default(RemoteWork));

            // handle deletion event
            Subject.Handle(new WorkInfoRefreshedEvent(remoteWork.Researcher, new List<Work>(), new List<Work>(), remoteWork.Works));

            // verify download has null remote work
            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteWork.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_episodes()
        {
            GivenDownloadHistory();

            var remoteEpisode = new RemoteWork
            {
                Researcher = new Researcher() { Id = 5 },
                Works = new List<Work> { new Work { Id = 4 } },
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    WorkTitle = "TV Series"
                }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<int>(), It.IsAny<List<int>>()))
                  .Returns(default(RemoteWork));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<EntityHistory>());

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Series - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<int>(), It.IsAny<List<int>>()))
                  .Returns(default(RemoteWork));

            Subject.Handle(new WorkInfoRefreshedEvent(remoteEpisode.Researcher, new List<Work>(), new List<Work>(), remoteEpisode.Works));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteWork.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_series()
        {
            GivenDownloadHistory();

            var remoteEpisode = new RemoteWork
            {
                Researcher = new Researcher() { Id = 5 },
                Works = new List<Work> { new Work { Id = 4 } },
                ParsedWorkInfo = new ParsedWorkInfo()
                {
                    WorkTitle = "TV Series",
                }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<int>(), It.IsAny<List<int>>()))
                  .Returns(default(RemoteWork));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns(new List<EntityHistory>());

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "TV Series - S01E01",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<int>(), It.IsAny<List<int>>()))
                  .Returns(default(RemoteWork));

            Subject.Handle(new ResearcherDeletedEvent(remoteEpisode.Researcher, true, true));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteWork.Should().BeNull();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_keep_a_download_without_its_deleted_researcher_or_work(bool researcherDeleted)
        {
            var researcher = new Researcher { Id = 5 };
            var work = new Work { Id = 4 };
            var mapped = new RemoteWork { Researcher = researcher, Works = new List<Work> { work } };

            Mocker.GetMock<IParsingService>().Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<SearchCriteriaBase>())).Returns(() => mapped);
            Mocker.GetMock<IHistoryService>().Setup(s => s.FindByDownloadId(It.IsAny<string>())).Returns(new List<EntityHistory>());

            // As the database does for an ID that doesn't exist
            Mocker.GetMock<IParsingService>().Setup(s => s.Map(It.IsAny<ParsedWorkInfo>(), It.IsAny<int>(), It.IsAny<IEnumerable<int>>())).Throws(new ModelNotFoundException(typeof(Researcher), 0));

            Subject.TrackDownload(new DownloadClientDefinition { Id = 1 }, new DownloadClientItem
            {
                Title = "Audio Author - Audio Book [2018 - FLAC]",
                DownloadId = "1",
                DownloadClientInfo = new DownloadClientItemClientInfo { Name = "Client" }
            });

            mapped = new RemoteWork();

            if (researcherDeleted)
            {
                Subject.Handle(new ResearcherDeletedEvent(researcher, true, true));
            }
            else
            {
                Subject.Handle(new WorkInfoRefreshedEvent(researcher, new List<Work>(), new List<Work>(), new List<Work> { work }));
            }

            Subject.GetTrackedDownloads().Single().RemoteWork.Should().BeSameAs(mapped);
        }
    }
}
