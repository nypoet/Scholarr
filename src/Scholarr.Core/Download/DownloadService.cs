using System;
using System.Threading.Tasks;
using NLog;
using Scholarr.Common.EnsureThat;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Common.TPL;
using Scholarr.Core.Download.Clients;
using Scholarr.Core.Download.Pending;
using Scholarr.Core.Exceptions;
using Scholarr.Core.Indexers;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Download
{
    public interface IDownloadService
    {
        Task DownloadReport(RemoteWork remoteWork, int? downloadClientId);
    }

    public class DownloadService : IDownloadService
    {
        private readonly IProvideDownloadClient _downloadClientProvider;
        private readonly IDownloadClientStatusService _downloadClientStatusService;
        private readonly IIndexerFactory _indexerFactory;
        private readonly IIndexerStatusService _indexerStatusService;
        private readonly IRateLimitService _rateLimitService;
        private readonly IEventAggregator _eventAggregator;
        private readonly ISeedConfigProvider _seedConfigProvider;
        private readonly Logger _logger;

        public DownloadService(IProvideDownloadClient downloadClientProvider,
                               IDownloadClientStatusService downloadClientStatusService,
                               IIndexerFactory indexerFactory,
                               IIndexerStatusService indexerStatusService,
                               IRateLimitService rateLimitService,
                               IEventAggregator eventAggregator,
                               ISeedConfigProvider seedConfigProvider,
                               Logger logger)
        {
            _downloadClientProvider = downloadClientProvider;
            _downloadClientStatusService = downloadClientStatusService;
            _indexerFactory = indexerFactory;
            _indexerStatusService = indexerStatusService;
            _rateLimitService = rateLimitService;
            _eventAggregator = eventAggregator;
            _seedConfigProvider = seedConfigProvider;
            _logger = logger;
        }

        public async Task DownloadReport(RemoteWork remoteWork, int? downloadClientId)
        {
            var filterBlockedClients = remoteWork.Release.PendingReleaseReason == PendingReleaseReason.DownloadClientUnavailable;

            var tags = remoteWork.Researcher?.Tags;

            var downloadClient = downloadClientId.HasValue
                ? _downloadClientProvider.Get(downloadClientId.Value)
                : _downloadClientProvider.GetDownloadClient(remoteWork.Release.DownloadProtocol, remoteWork.Release.IndexerId, filterBlockedClients, tags);

            await DownloadReport(remoteWork, downloadClient);
        }

        private async Task DownloadReport(RemoteWork remoteWork, IDownloadClient downloadClient)
        {
            Ensure.That(remoteWork.Researcher, () => remoteWork.Researcher).IsNotNull();
            Ensure.That(remoteWork.Books, () => remoteWork.Books).HasItems();

            var downloadTitle = remoteWork.Release.Title;

            if (downloadClient == null)
            {
                throw new DownloadClientUnavailableException($"{remoteWork.Release.DownloadProtocol} Download client isn't configured yet");
            }

            // Get the seed configuration for this release.
            remoteWork.SeedConfiguration = _seedConfigProvider.GetSeedConfiguration(remoteWork);

            // Limit grabs to 2 per second.
            if (remoteWork.Release.DownloadUrl.IsNotNullOrWhiteSpace() && !remoteWork.Release.DownloadUrl.StartsWith("magnet:"))
            {
                var url = new HttpUri(remoteWork.Release.DownloadUrl);
                await _rateLimitService.WaitAndPulseAsync(url.Host, TimeSpan.FromSeconds(2));
            }

            IIndexer indexer = null;

            if (remoteWork.Release.IndexerId > 0)
            {
                indexer = _indexerFactory.GetInstance(_indexerFactory.Get(remoteWork.Release.IndexerId));
            }

            string downloadClientId;
            try
            {
                downloadClientId = await downloadClient.Download(remoteWork, indexer);
                _downloadClientStatusService.RecordSuccess(downloadClient.Definition.Id);
                _indexerStatusService.RecordSuccess(remoteWork.Release.IndexerId);
            }
            catch (ReleaseUnavailableException)
            {
                _logger.Trace("Release {0} no longer available on indexer.", remoteWork);
                throw;
            }
            catch (ReleaseBlockedException)
            {
                _logger.Trace("Release {0} previously added to blocklist, not sending to download client again.", remoteWork);
                throw;
            }
            catch (DownloadClientRejectedReleaseException)
            {
                _logger.Trace("Release {0} rejected by download client, possible duplicate.", remoteWork);
                throw;
            }
            catch (ReleaseDownloadException ex)
            {
                if (ex.InnerException is TooManyRequestsException http429)
                {
                    _indexerStatusService.RecordFailure(remoteWork.Release.IndexerId, http429.RetryAfter);
                }
                else
                {
                    _indexerStatusService.RecordFailure(remoteWork.Release.IndexerId);
                }

                throw;
            }

            var workGrabbedEvent = new WorkGrabbedEvent(remoteWork);
            workGrabbedEvent.DownloadClient = downloadClient.Name;
            workGrabbedEvent.DownloadClientId = downloadClient.Definition.Id;
            workGrabbedEvent.DownloadClientName = downloadClient.Definition.Name;

            if (downloadClientId.IsNotNullOrWhiteSpace())
            {
                workGrabbedEvent.DownloadId = downloadClientId;
            }

            _logger.ProgressInfo("Report sent to {0} from indexer {1}. {2}", downloadClient.Definition.Name, remoteWork.Release.Indexer, downloadTitle);
            _eventAggregator.PublishEvent(workGrabbedEvent);
        }
    }
}
