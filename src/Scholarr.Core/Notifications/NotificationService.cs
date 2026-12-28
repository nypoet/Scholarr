using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Download;
using Scholarr.Core.HealthCheck;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Qualities;
using Scholarr.Core.ThingiProvider;
using Scholarr.Core.Update.History.Events;

namespace Scholarr.Core.Notifications
{
    public class NotificationService
        : IHandle<WorkGrabbedEvent>,
          IHandle<WorkImportedEvent>,
          IHandle<ResearcherRenamedEvent>,
          IHandle<ResearcherAddedEvent>,
          IHandle<ResearcherDeletedEvent>,
          IHandle<WorkDeletedEvent>,
          IHandle<WorkFileDeletedEvent>,
          IHandle<HealthCheckFailedEvent>,
          IHandle<DownloadFailedEvent>,
          IHandle<WorkImportIncompleteEvent>,
          IHandleAsync<DeleteCompletedEvent>,
          IHandle<UpdateInstalledEvent>
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly INotificationStatusService _notificationStatusService;
        private readonly Logger _logger;

        public NotificationService(INotificationFactory notificationFactory, INotificationStatusService notificationStatusService, Logger logger)
        {
            _notificationFactory = notificationFactory;
            _notificationStatusService = notificationStatusService;
            _logger = logger;
        }

        // "Preprint PDF v3", "Preprint PDF" when the version isn't known, "Published version PDF Proper"
        internal static string QualityText(QualityModel quality)
        {
            if (quality.IsArxivVersion())
            {
                var version = quality.ArxivVersionLabel();

                return version.IsNullOrWhiteSpace() ? quality.Quality.ToString() : $"{quality.Quality} {version}";
            }

            return quality.Revision.Version > 1 ? $"{quality.Quality} Proper" : quality.Quality.ToString();
        }

        private string GetMessage(Researcher researcher, List<Work> works, QualityModel quality)
        {
            var qualityString = QualityText(quality);

            var workTitles = string.Join(" + ", works.Select(e => e.Title));

            return string.Format("{0} - {1} - [{2}]",
                                    researcher.Name,
                                    workTitles,
                                    qualityString);
        }

        private string GetWorkDownloadMessage(Researcher researcher, Work work, List<WorkFile> tracks)
        {
            return string.Format("{0} - {1} ({2} Files Imported)",
                researcher.Name,
                work.Title,
                tracks.Count);
        }

        private string GetWorkIncompleteImportMessage(string source)
        {
            return string.Format("Scholarr failed to Import all files for {0}",
                source);
        }

        private string FormatMissing(object value)
        {
            var text = value?.ToString();
            return text.IsNullOrWhiteSpace() ? "<missing>" : text;
        }

        private bool ShouldHandleResearcher(ProviderDefinition definition, Researcher researcher)
        {
            if (definition.Tags.Empty())
            {
                _logger.Debug("No tags set for this notification.");
                return true;
            }

            if (definition.Tags.Intersect(researcher.Tags).Any())
            {
                _logger.Debug("Notification and researcher have one or more intersecting tags.");
                return true;
            }

            //TODO: this message could be more clear
            _logger.Debug("{0} does not have any intersecting tags with {1}. Notification will not be sent.", definition.Name, researcher.Name);
            return false;
        }

        private bool ShouldHandleHealthFailure(HealthCheck.HealthCheck healthCheck, bool includeWarnings)
        {
            if (healthCheck.Type == HealthCheckResult.Error)
            {
                return true;
            }

            if (healthCheck.Type == HealthCheckResult.Warning && includeWarnings)
            {
                return true;
            }

            return false;
        }

        public void Handle(WorkGrabbedEvent message)
        {
            var grabMessage = new GrabMessage
            {
                Message = GetMessage(message.Work.Researcher, message.Work.Works, message.Work.ParsedWorkInfo.Quality),
                Researcher = message.Work.Researcher,
                Quality = message.Work.ParsedWorkInfo.Quality,
                RemoteWork = message.Work,
                DownloadClientName = message.DownloadClientName,
                DownloadClientType = message.DownloadClient,
                DownloadId = message.DownloadId
            };

            foreach (var notification in _notificationFactory.OnGrabEnabled())
            {
                try
                {
                    if (!ShouldHandleResearcher(notification.Definition, message.Work.Researcher))
                    {
                        continue;
                    }

                    notification.OnGrab(grabMessage);
                    _notificationStatusService.RecordSuccess(notification.Definition.Id);
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Error(ex, "Unable to send OnGrab notification to {0}", notification.Definition.Name);
                }
            }
        }

        public void Handle(WorkImportedEvent message)
        {
            if (!message.NewDownload)
            {
                return;
            }

            var downloadMessage = new WorkDownloadMessage
            {
                Message = GetWorkDownloadMessage(message.Researcher, message.Work, message.ImportedWorks),
                Researcher = message.Researcher,
                Work = message.Work,
                DownloadClientInfo = message.DownloadClientInfo,
                DownloadId = message.DownloadId,
                WorkFiles = message.ImportedWorks,
                OldFiles = message.OldFiles,
            };

            foreach (var notification in _notificationFactory.OnReleaseImportEnabled())
            {
                try
                {
                    if (ShouldHandleResearcher(notification.Definition, message.Researcher))
                    {
                        if (downloadMessage.OldFiles.Empty() || ((NotificationDefinition)notification.Definition).OnUpgrade)
                        {
                            notification.OnReleaseImport(downloadMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnReleaseImport notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(ResearcherRenamedEvent message)
        {
            foreach (var notification in _notificationFactory.OnRenameEnabled())
            {
                try
                {
                    if (ShouldHandleResearcher(notification.Definition, message.Researcher))
                    {
                        notification.OnRename(message.Researcher, message.RenamedFiles);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnRename notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(ResearcherAddedEvent message)
        {
            foreach (var notification in _notificationFactory.OnResearcherAddedEnabled())
            {
                try
                {
                    if (ShouldHandleResearcher(notification.Definition, message.Researcher))
                    {
                        notification.OnResearcherAdded(message.Researcher);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnResearcherAdded notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(ResearcherDeletedEvent message)
        {
            var deleteMessage = new ResearcherDeleteMessage(message.Researcher, message.DeleteFiles);

            foreach (var notification in _notificationFactory.OnResearcherDeleteEnabled())
            {
                try
                {
                    if (ShouldHandleResearcher(notification.Definition, deleteMessage.Researcher))
                    {
                        notification.OnResearcherDelete(deleteMessage);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnResearcherDelete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(WorkDeletedEvent message)
        {
            // The message about the researcher covers their works (#145)
            if (message.WithResearcher)
            {
                return;
            }

            var deleteMessage = new WorkDeleteMessage(message.Work, message.DeleteFiles);

            foreach (var notification in _notificationFactory.OnWorkDeleteEnabled())
            {
                try
                {
                    if (ShouldHandleResearcher(notification.Definition, deleteMessage.Work.Researcher))
                    {
                        notification.OnWorkDelete(deleteMessage);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnWorkDelete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(WorkFileDeletedEvent message)
        {
            var deleteMessage = new WorkFileDeleteMessage();

            var work = new List<Work> { message.WorkFile.WorkVersion.Value.Work };

            deleteMessage.Message = GetMessage(message.WorkFile.Researcher, work, message.WorkFile.Quality);
            deleteMessage.WorkFile = message.WorkFile;
            deleteMessage.Work = message.WorkFile.WorkVersion.Value.Work;
            deleteMessage.Reason = message.Reason;

            foreach (var notification in _notificationFactory.OnWorkFileDeleteEnabled())
            {
                try
                {
                    if (message.Reason != MediaFiles.DeleteMediaFileReason.Upgrade || ((NotificationDefinition)notification.Definition).OnWorkFileDeleteForUpgrade)
                    {
                        if (ShouldHandleResearcher(notification.Definition, message.WorkFile.Researcher))
                        {
                            notification.OnWorkFileDelete(deleteMessage);
                            _notificationStatusService.RecordSuccess(notification.Definition.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnWorkFileDelete notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(HealthCheckFailedEvent message)
        {
            // Don't send health check notifications during the start up grace period,
            // once that duration expires they they'll be retested and fired off if necessary.
            if (message.IsInStartupGracePeriod)
            {
                return;
            }

            foreach (var notification in _notificationFactory.OnHealthIssueEnabled())
            {
                try
                {
                    if (ShouldHandleHealthFailure(message.HealthCheck, ((NotificationDefinition)notification.Definition).IncludeHealthWarnings))
                    {
                        notification.OnHealthIssue(message.HealthCheck);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnHealthIssue notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(DownloadFailedEvent message)
        {
            var downloadFailedMessage = new DownloadFailedMessage
            {
                DownloadId = message.DownloadId,
                DownloadClient = message.DownloadClient,
                Quality = message.Quality,
                SourceTitle = message.SourceTitle,
                Message = message.Message
            };

            foreach (var notification in _notificationFactory.OnDownloadFailureEnabled())
            {
                try
                {
                    if (ShouldHandleResearcher(notification.Definition, message.TrackedDownload.RemoteWork.Researcher))
                    {
                        notification.OnDownloadFailure(downloadFailedMessage);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnDownloadFailure notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(WorkImportIncompleteEvent message)
        {
            // TODO: Build out this message so that we can pass on what failed and what was successful
            var downloadMessage = new WorkDownloadMessage
            {
                Message = GetWorkIncompleteImportMessage(message.TrackedDownload.DownloadItem.Title)
            };

            foreach (var notification in _notificationFactory.OnImportFailureEnabled())
            {
                try
                {
                    if (ShouldHandleResearcher(notification.Definition, message.TrackedDownload.RemoteWork.Researcher))
                    {
                        notification.OnImportFailure(downloadMessage);
                        _notificationStatusService.RecordSuccess(notification.Definition.Id);
                    }
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnImportFailure notification to: " + notification.Definition.Name);
                }
            }
        }

        public void Handle(UpdateInstalledEvent message)
        {
            var updateMessage = new ApplicationUpdateMessage();
            updateMessage.Message = $"Scholarr updated from {message.PreviousVerison.ToString()} to {message.NewVersion.ToString()}";
            updateMessage.PreviousVersion = message.PreviousVerison;
            updateMessage.NewVersion = message.NewVersion;

            foreach (var notification in _notificationFactory.OnApplicationUpdateEnabled())
            {
                try
                {
                    notification.OnApplicationUpdate(updateMessage);
                    _notificationStatusService.RecordSuccess(notification.Definition.Id);
                }
                catch (Exception ex)
                {
                    _notificationStatusService.RecordFailure(notification.Definition.Id);
                    _logger.Warn(ex, "Unable to send OnApplicationUpdate notification to: " + notification.Definition.Name);
                }
            }
        }

        public void HandleAsync(DeleteCompletedEvent message)
        {
            ProcessQueue();
        }

        private void ProcessQueue()
        {
            foreach (var notification in _notificationFactory.GetAvailableProviders())
            {
                try
                {
                    notification.ProcessQueue();
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to process notification queue for " + notification.Definition.Name);
                }
            }
        }
    }
}
