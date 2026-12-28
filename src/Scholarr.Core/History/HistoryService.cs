using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Serializer;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Datastore;
using Scholarr.Core.Download;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.History
{
    public interface IHistoryService
    {
        PagingSpec<EntityHistory> Paged(PagingSpec<EntityHistory> pagingSpec);
        EntityHistory MostRecentForWork(int workId);
        EntityHistory MostRecentForDownloadId(string downloadId);
        EntityHistory Get(int historyId);
        List<EntityHistory> GetByResearcher(int researcherId, EntityHistoryEventType? eventType);
        List<EntityHistory> GetByWork(int workId, EntityHistoryEventType? eventType);
        List<EntityHistory> Find(string downloadId, EntityHistoryEventType eventType);
        List<EntityHistory> FindByDownloadId(string downloadId);
        string FindDownloadId(TrackImportedEvent trackedDownload);
        List<EntityHistory> Since(DateTime date, EntityHistoryEventType? eventType);
        void UpdateMany(IList<EntityHistory> items);
    }

    public class HistoryService : IHistoryService,
                                  IHandle<WorkGrabbedEvent>,
                                  IHandle<WorkImportIncompleteEvent>,
                                  IHandle<TrackImportedEvent>,
                                  IHandle<DownloadFailedEvent>,
                                  IHandle<WorkFileDeletedEvent>,
                                  IHandle<WorkFileRenamedEvent>,
                                  IHandle<PdfDetailsWrittenEvent>,
                                  IHandle<PdfDetailsRemovedEvent>,
                                  IHandle<ResearcherDeletedEvent>,
                                  IHandle<WorksHandedOverEvent>,
                                  IHandle<DownloadIgnoredEvent>
    {
        private readonly IHistoryRepository _historyRepository;
        private readonly Logger _logger;

        public HistoryService(IHistoryRepository historyRepository, Logger logger)
        {
            _historyRepository = historyRepository;
            _logger = logger;
        }

        public PagingSpec<EntityHistory> Paged(PagingSpec<EntityHistory> pagingSpec)
        {
            return _historyRepository.GetPaged(pagingSpec);
        }

        public EntityHistory MostRecentForWork(int workId)
        {
            return _historyRepository.MostRecentForWork(workId);
        }

        public EntityHistory MostRecentForDownloadId(string downloadId)
        {
            return _historyRepository.MostRecentForDownloadId(downloadId);
        }

        public EntityHistory Get(int historyId)
        {
            return _historyRepository.Get(historyId);
        }

        public List<EntityHistory> GetByResearcher(int researcherId, EntityHistoryEventType? eventType)
        {
            return _historyRepository.GetByResearcher(researcherId, eventType);
        }

        public List<EntityHistory> GetByWork(int workId, EntityHistoryEventType? eventType)
        {
            return _historyRepository.GetByWork(workId, eventType);
        }

        public List<EntityHistory> Find(string downloadId, EntityHistoryEventType eventType)
        {
            return _historyRepository.FindByDownloadId(downloadId).Where(c => c.EventType == eventType).ToList();
        }

        public List<EntityHistory> FindByDownloadId(string downloadId)
        {
            return _historyRepository.FindByDownloadId(downloadId);
        }

        public string FindDownloadId(TrackImportedEvent trackedDownload)
        {
            _logger.Debug("Trying to find downloadId for {0} from history", trackedDownload.ImportedWork.Path);

            var workIds = new List<int> { trackedDownload.WorkInfo.Work.Id };
            var allHistory = _historyRepository.FindDownloadHistory(trackedDownload.WorkInfo.Researcher.Id, trackedDownload.ImportedWork.Quality);

            //Find download related items for these episodes
            var worksHistory = allHistory.Where(h => workIds.Contains(h.WorkId)).ToList();

            var processedDownloadId = worksHistory
                .Where(c => c.EventType != EntityHistoryEventType.Grabbed && c.DownloadId != null)
                .Select(c => c.DownloadId);

            var stillDownloading = worksHistory.Where(c => c.EventType == EntityHistoryEventType.Grabbed && !processedDownloadId.Contains(c.DownloadId)).ToList();

            string downloadId = null;

            if (stillDownloading.Any())
            {
                var matchingHistory = stillDownloading.Where(c => c.WorkId == trackedDownload.WorkInfo.Work.Id).ToList();

                if (matchingHistory.Count != 1)
                {
                    return null;
                }

                var newDownloadId = matchingHistory.Single().DownloadId;

                if (downloadId == null || downloadId == newDownloadId)
                {
                    downloadId = newDownloadId;
                }
                else
                {
                    return null;
                }
            }

            return downloadId;
        }

        public void Handle(WorkGrabbedEvent message)
        {
            foreach (var work in message.Work.Works)
            {
                var history = new EntityHistory
                {
                    EventType = EntityHistoryEventType.Grabbed,
                    Date = DateTime.UtcNow,
                    Quality = message.Work.ParsedWorkInfo.Quality,
                    SourceTitle = message.Work.Release.Title,
                    ResearcherId = work.ResearcherId,
                    WorkId = work.Id,
                    DownloadId = message.DownloadId
                };

                history.Data.Add("Indexer", message.Work.Release.Indexer);
                history.Data.Add("NzbInfoUrl", message.Work.Release.InfoUrl);
                history.Data.Add("ReleaseGroup", message.Work.ParsedWorkInfo.ReleaseGroup);
                history.Data.Add("Age", message.Work.Release.Age.ToString());
                history.Data.Add("AgeHours", message.Work.Release.AgeHours.ToString());
                history.Data.Add("AgeMinutes", message.Work.Release.AgeMinutes.ToString());
                history.Data.Add("PublishedDate", message.Work.Release.PublishDate.ToString("s") + "Z");
                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.DownloadClientName);
                history.Data.Add("Size", message.Work.Release.Size.ToString());
                history.Data.Add("DownloadUrl", message.Work.Release.DownloadUrl);
                history.Data.Add("Guid", message.Work.Release.Guid);
                history.Data.Add("Protocol", ((int)message.Work.Release.DownloadProtocol).ToString());
                history.Data.Add("DownloadForced", (!message.Work.DownloadAllowed).ToString());
                history.Data.Add("CustomFormatScore", message.Work.CustomFormatScore.ToString());
                history.Data.Add("ReleaseSource", message.Work.ReleaseSource.ToString());
                history.Data.Add("IndexerFlags", message.Work.Release.IndexerFlags.ToString());

                if (!message.Work.ParsedWorkInfo.ReleaseHash.IsNullOrWhiteSpace())
                {
                    history.Data.Add("ReleaseHash", message.Work.ParsedWorkInfo.ReleaseHash);
                }

                if (message.Work.Release is TorrentInfo torrentRelease)
                {
                    history.Data.Add("TorrentInfoHash", torrentRelease.InfoHash);
                }

                _historyRepository.Insert(history);
            }
        }

        public void Handle(WorkImportIncompleteEvent message)
        {
            if (message.TrackedDownload.RemoteWork == null)
            {
                return;
            }

            foreach (var work in message.TrackedDownload.RemoteWork.Works)
            {
                var history = new EntityHistory
                {
                    EventType = EntityHistoryEventType.WorkImportIncomplete,
                    Date = DateTime.UtcNow,
                    Quality = message.TrackedDownload.RemoteWork.ParsedWorkInfo?.Quality ?? new QualityModel(),
                    SourceTitle = message.TrackedDownload.DownloadItem.Title,
                    ResearcherId = work.ResearcherId,
                    WorkId = work.Id,
                    DownloadId = message.TrackedDownload.DownloadItem.DownloadId
                };

                history.Data.Add("StatusMessages", message.TrackedDownload.StatusMessages.ToJson());
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteWork?.ParsedWorkInfo?.ReleaseGroup);
                history.Data.Add("IndexerFlags", message.TrackedDownload?.RemoteWork?.Release?.IndexerFlags.ToString());

                _historyRepository.Insert(history);
            }
        }

        public void Handle(TrackImportedEvent message)
        {
            if (!message.NewDownload)
            {
                return;
            }

            var downloadId = message.DownloadId;

            if (downloadId.IsNullOrWhiteSpace())
            {
                downloadId = FindDownloadId(message);
            }

            var history = new EntityHistory
            {
                EventType = EntityHistoryEventType.WorkFileImported,
                Date = DateTime.UtcNow,
                Quality = message.WorkInfo.Quality,
                SourceTitle = message.ImportedWork.SceneName ?? Path.GetFileNameWithoutExtension(message.WorkInfo.Path),
                ResearcherId = message.WorkInfo.Researcher.Id,
                WorkId = message.WorkInfo.Work.Id,
                DownloadId = downloadId
            };

            history.Data.Add("FileId", message.ImportedWork.Id.ToString());
            history.Data.Add("DroppedPath", message.WorkInfo.Path);
            history.Data.Add("ImportedPath", message.ImportedWork.Path);
            history.Data.Add("DownloadClient", message.DownloadClientInfo?.Type);
            history.Data.Add("DownloadClientName", message.DownloadClientInfo?.Name);
            history.Data.Add("ReleaseGroup", message.WorkInfo.ReleaseGroup);
            history.Data.Add("Size", message.WorkInfo.Size.ToString());
            history.Data.Add("IndexerFlags", message.WorkInfo.IndexerFlags.ToString());

            _historyRepository.Insert(history);
        }

        public void Handle(DownloadFailedEvent message)
        {
            foreach (var workId in message.WorkIds)
            {
                var history = new EntityHistory
                {
                    EventType = EntityHistoryEventType.DownloadFailed,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    ResearcherId = message.ResearcherId,
                    WorkId = workId,
                    DownloadId = message.DownloadId
                };

                history.Data.Add("DownloadClient", message.DownloadClient);
                history.Data.Add("DownloadClientName", message.TrackedDownload?.DownloadItem.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteWork?.ParsedWorkInfo?.ReleaseGroup ?? message.Data.GetValueOrDefault(EntityHistory.RELEASE_GROUP));
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString() ?? message.Data.GetValueOrDefault(EntityHistory.SIZE));
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteWork?.Release?.Indexer ?? message.Data.GetValueOrDefault(EntityHistory.INDEXER));

                _historyRepository.Insert(history);
            }
        }

        public void Handle(WorkFileDeletedEvent message)
        {
            if (message.Reason == DeleteMediaFileReason.NoLinkedEpisodes)
            {
                _logger.Debug("Removing work file from DB as part of cleanup routine, not creating history event.");
                return;
            }
            else if (message.Reason == DeleteMediaFileReason.ManualOverride)
            {
                _logger.Debug("Removing work file from DB as part of manual override of existing file, not creating history event.");
                return;
            }

            var history = new EntityHistory
            {
                EventType = EntityHistoryEventType.WorkFileDeleted,
                Date = DateTime.UtcNow,
                Quality = message.WorkFile.Quality,
                SourceTitle = message.WorkFile.Path,
                ResearcherId = message.WorkFile.Researcher.Value.Id,
                WorkId = message.WorkFile.WorkVersion.Value.WorkId
            };

            history.Data.Add("Reason", message.Reason.ToString());
            history.Data.Add("ReleaseGroup", message.WorkFile.ReleaseGroup);
            history.Data.Add("IndexerFlags", message.WorkFile.IndexerFlags.ToString());

            _historyRepository.Insert(history);
        }

        public void Handle(WorkFileRenamedEvent message)
        {
            var sourcePath = message.OriginalPath;
            var path = message.WorkFile.Path;

            var history = new EntityHistory
            {
                EventType = EntityHistoryEventType.WorkFileRenamed,
                Date = DateTime.UtcNow,
                Quality = message.WorkFile.Quality,
                SourceTitle = message.OriginalPath,
                ResearcherId = message.WorkFile.Researcher.Value.Id,
                WorkId = message.WorkFile.WorkVersion.Value.WorkId
            };

            history.Data.Add("SourcePath", sourcePath);
            history.Data.Add("Path", path);
            history.Data.Add("ReleaseGroup", message.WorkFile.ReleaseGroup);
            history.Data.Add("Size", message.WorkFile.Size.ToString());
            history.Data.Add("IndexerFlags", message.WorkFile.IndexerFlags.ToString());

            _historyRepository.Insert(history);
        }

        public void Handle(PdfDetailsWrittenEvent message)
        {
            var details = message.Details;
            var history = PdfDetailsHistory(EntityHistoryEventType.PdfDetailsWritten, message.WorkFile);

            history.Data.Add("Title", details.Title);
            history.Data.Add("Authors", string.Join("; ", details.Authors));
            history.Data.Add("Subject", details.Subject());
            history.Data.Add("Doi", details.Doi);
            history.Data.Add("ArxivId", details.ArxivId);

            _historyRepository.Insert(history);
        }

        public void Handle(PdfDetailsRemovedEvent message)
        {
            _historyRepository.Insert(PdfDetailsHistory(EntityHistoryEventType.PdfDetailsRemoved, message.WorkFile));
        }

        private static EntityHistory PdfDetailsHistory(EntityHistoryEventType eventType, WorkFile workFile)
        {
            return new EntityHistory
            {
                EventType = eventType,
                Date = DateTime.UtcNow,
                Quality = workFile.Quality,
                SourceTitle = workFile.Path,
                ResearcherId = workFile.Researcher.Value.Id,
                WorkId = workFile.WorkVersion.Value.WorkId
            };
        }

        public void Handle(WorksHandedOverEvent message)
        {
            var items = message.Works.SelectMany(b => _historyRepository.GetByWork(b.Id, null)).ToList();
            items.ForEach(h => h.ResearcherId = message.To.Id);
            _historyRepository.UpdateMany(items);
        }

        public void Handle(ResearcherDeletedEvent message)
        {
            _historyRepository.DeleteForResearcher(message.Researcher.Id);
        }

        public void Handle(DownloadIgnoredEvent message)
        {
            var historyToAdd = new List<EntityHistory>();
            foreach (var workId in message.WorkIds)
            {
                var history = new EntityHistory
                {
                    EventType = EntityHistoryEventType.DownloadIgnored,
                    Date = DateTime.UtcNow,
                    Quality = message.Quality,
                    SourceTitle = message.SourceTitle,
                    ResearcherId = message.ResearcherId,
                    WorkId = workId,
                    DownloadId = message.DownloadId
                };

                history.Data.Add("DownloadClient", message.DownloadClientInfo.Name);
                history.Data.Add("Message", message.Message);
                history.Data.Add("ReleaseGroup", message.TrackedDownload?.RemoteWork?.ParsedWorkInfo?.ReleaseGroup);
                history.Data.Add("Size", message.TrackedDownload?.DownloadItem.TotalSize.ToString());
                history.Data.Add("Indexer", message.TrackedDownload?.RemoteWork?.Release?.Indexer);

                historyToAdd.Add(history);
            }

            _historyRepository.InsertMany(historyToAdd);
        }

        public List<EntityHistory> Since(DateTime date, EntityHistoryEventType? eventType)
        {
            return _historyRepository.Since(date, eventType);
        }

        public void UpdateMany(IList<EntityHistory> items)
        {
            _historyRepository.UpdateMany(items);
        }
    }
}
