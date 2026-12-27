using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Download;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.History;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadAlreadyImportedFixture : CoreTest<TrackedDownloadAlreadyImported>
    {
        private List<Work> _works;
        private TrackedDownload _trackedDownload;
        private List<EntityHistory> _historyItems;

        [SetUp]
        public void Setup()
        {
            _works = new List<Work>();

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                      .With(r => r.Books = _works)
                                                      .Build();

            var downloadItem = Builder<DownloadClientItem>.CreateNew().Build();

            _trackedDownload = Builder<TrackedDownload>.CreateNew()
                                                       .With(t => t.RemoteWork = remoteWork)
                                                       .With(t => t.DownloadItem = downloadItem)
                                                       .Build();

            _historyItems = new List<EntityHistory>();
        }

        public void GivenEpisodes(int count)
        {
            _works.AddRange(Builder<Work>.CreateListOfSize(count)
                                               .BuildList());
        }

        public void GivenHistoryForEpisode(Work episode, params EntityHistoryEventType[] eventTypes)
        {
            foreach (var eventType in eventTypes)
            {
                _historyItems.Add(
                    Builder<EntityHistory>.CreateNew()
                                            .With(h => h.BookId = episode.Id)
                                            .With(h => h.EventType = eventType)
                                            .Build());
            }
        }

        [Test]
        public void should_return_false_if_there_is_no_history()
        {
            GivenEpisodes(1);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_false_if_single_episode_download_is_not_imported()
        {
            GivenEpisodes(1);

            GivenHistoryForEpisode(_works[0], EntityHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_false_if_no_episode_in_multi_episode_download_is_imported()
        {
            GivenEpisodes(2);

            GivenHistoryForEpisode(_works[0], EntityHistoryEventType.Grabbed);
            GivenHistoryForEpisode(_works[1], EntityHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_should_return_false_if_only_one_episode_in_multi_episode_download_is_imported()
        {
            GivenEpisodes(2);

            GivenHistoryForEpisode(_works[0], EntityHistoryEventType.BookFileImported, EntityHistoryEventType.Grabbed);
            GivenHistoryForEpisode(_works[1], EntityHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeFalse();
        }

        [Test]
        public void should_return_true_if_single_episode_download_is_imported()
        {
            GivenEpisodes(1);

            GivenHistoryForEpisode(_works[0], EntityHistoryEventType.BookFileImported, EntityHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeTrue();
        }

        [Test]
        public void should_return_true_if_multi_episode_download_is_imported()
        {
            GivenEpisodes(2);

            GivenHistoryForEpisode(_works[0], EntityHistoryEventType.BookFileImported, EntityHistoryEventType.Grabbed);
            GivenHistoryForEpisode(_works[1], EntityHistoryEventType.BookFileImported, EntityHistoryEventType.Grabbed);

            Subject.IsImported(_trackedDownload, _historyItems)
                   .Should()
                   .BeTrue();
        }
    }
}
