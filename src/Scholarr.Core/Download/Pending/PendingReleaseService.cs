using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Crypto;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Configuration;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download.Aggregation;
using Scholarr.Core.Indexers;
using Scholarr.Core.Jobs;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Delay;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Download.Pending
{
    public interface IPendingReleaseService
    {
        void Add(DownloadDecision decision, PendingReleaseReason reason);
        void AddMany(List<Tuple<DownloadDecision, PendingReleaseReason>> decisions);
        List<ReleaseInfo> GetPending();
        List<RemoteWork> GetPendingRemoteWorks(int researcherId);
        List<Queue.Queue> GetPendingQueue();
        Queue.Queue FindPendingQueueItem(int queueId);
        void RemovePendingQueueItems(int queueId);
        RemoteWork OldestPendingRelease(int researcherId, int[] workIds);
    }

    public class PendingReleaseService : IPendingReleaseService,
                                         IHandle<ResearcherDeletedEvent>,
                                         IHandle<WorkGrabbedEvent>,
                                         IHandle<RssSyncCompleteEvent>
    {
        private readonly IIndexerStatusService _indexerStatusService;
        private readonly IPendingReleaseRepository _repository;
        private readonly IResearcherService _researcherService;
        private readonly IParsingService _parsingService;
        private readonly IDelayProfileService _delayProfileService;
        private readonly ITaskManager _taskManager;
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IRemoteWorkAggregationService _aggregationService;
        private readonly IDownloadClientFactory _downloadClientFactory;
        private readonly IIndexerFactory _indexerFactory;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public PendingReleaseService(IIndexerStatusService indexerStatusService,
                                    IPendingReleaseRepository repository,
                                    IResearcherService researcherService,
                                    IParsingService parsingService,
                                    IDelayProfileService delayProfileService,
                                    ITaskManager taskManager,
                                    IConfigService configService,
                                    ICustomFormatCalculationService formatCalculator,
                                    IRemoteWorkAggregationService aggregationService,
                                    IDownloadClientFactory downloadClientFactory,
                                    IIndexerFactory indexerFactory,
                                    IEventAggregator eventAggregator,
                                    Logger logger)
        {
            _indexerStatusService = indexerStatusService;
            _repository = repository;
            _researcherService = researcherService;
            _parsingService = parsingService;
            _delayProfileService = delayProfileService;
            _taskManager = taskManager;
            _configService = configService;
            _formatCalculator = formatCalculator;
            _aggregationService = aggregationService;
            _downloadClientFactory = downloadClientFactory;
            _indexerFactory = indexerFactory;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Add(DownloadDecision decision, PendingReleaseReason reason)
        {
            AddMany(new List<Tuple<DownloadDecision, PendingReleaseReason>> { Tuple.Create(decision, reason) });
        }

        public void AddMany(List<Tuple<DownloadDecision, PendingReleaseReason>> decisions)
        {
            foreach (var researcherDecisions in decisions.GroupBy(v => v.Item1.RemoteWork.Researcher.Id))
            {
                var researcher = researcherDecisions.First().Item1.RemoteWork.Researcher;
                var alreadyPending = _repository.AllByResearcherId(researcher.Id);

                alreadyPending = IncludeRemoteWorks(alreadyPending, researcherDecisions.ToDictionaryIgnoreDuplicates(v => v.Item1.RemoteWork.Release.Title, v => v.Item1.RemoteWork));
                var alreadyPendingByWork = CreateWorkLookup(alreadyPending);

                foreach (var pair in researcherDecisions)
                {
                    var decision = pair.Item1;
                    var reason = pair.Item2;

                    var workIds = decision.RemoteWork.Works.Select(e => e.Id);

                    var existingReports = workIds.SelectMany(v => alreadyPendingByWork[v])
                                                    .Distinct().ToList();

                    var matchingReports = existingReports.Where(MatchingReleasePredicate(decision.RemoteWork.Release)).ToList();

                    if (matchingReports.Any())
                    {
                        var matchingReport = matchingReports.First();

                        if (matchingReport.Reason != reason)
                        {
                            if (matchingReport.Reason == PendingReleaseReason.DownloadClientUnavailable)
                            {
                                _logger.Debug("The release {0} is already pending with reason {1}, not changing reason", decision.RemoteWork, matchingReport.Reason);
                            }
                            else
                            {
                                _logger.Debug("The release {0} is already pending with reason {1}, changing to {2}", decision.RemoteWork, matchingReport.Reason, reason);
                                matchingReport.Reason = reason;
                                _repository.Update(matchingReport);
                            }
                        }
                        else
                        {
                            _logger.Debug("The release {0} is already pending with reason {1}, not adding again", decision.RemoteWork, reason);
                        }

                        if (matchingReports.Count() > 1)
                        {
                            _logger.Debug("The release {0} had {1} duplicate pending, removing duplicates.", decision.RemoteWork, matchingReports.Count() - 1);

                            foreach (var duplicate in matchingReports.Skip(1))
                            {
                                _repository.Delete(duplicate.Id);
                                alreadyPending.Remove(duplicate);
                                alreadyPendingByWork = CreateWorkLookup(alreadyPending);
                            }
                        }

                        continue;
                    }

                    _logger.Debug("Adding release {0} to pending releases with reason {1}", decision.RemoteWork, reason);
                    Insert(decision, reason);
                }
            }
        }

        public List<ReleaseInfo> GetPending()
        {
            var releases = _repository.All().Select(p =>
            {
                var release = p.Release;

                release.PendingReleaseReason = p.Reason;

                return release;
            }).ToList();

            if (releases.Any())
            {
                releases = FilterBlockedIndexers(releases);
            }

            return releases;
        }

        public List<RemoteWork> GetPendingRemoteWorks(int researcherId)
        {
            return IncludeRemoteWorks(_repository.AllByResearcherId(researcherId)).Select(v => v.RemoteWork).ToList();
        }

        public List<Queue.Queue> GetPendingQueue()
        {
            var queued = new List<Queue.Queue>();

            var nextRssSync = new Lazy<DateTime>(() => _taskManager.GetNextExecution(typeof(RssSyncCommand)));

            var pendingReleases = IncludeRemoteWorks(_repository.WithoutFallback());
            foreach (var pendingRelease in pendingReleases)
            {
                foreach (var work in pendingRelease.RemoteWork.Works)
                {
                    var ect = pendingRelease.Release.PublishDate.AddMinutes(GetDelay(pendingRelease.RemoteWork));

                    if (ect < nextRssSync.Value)
                    {
                        ect = nextRssSync.Value;
                    }
                    else
                    {
                        ect = ect.AddMinutes(_configService.RssSyncInterval);
                    }

                    var timeleft = ect.Subtract(DateTime.UtcNow);

                    if (timeleft.TotalSeconds < 0)
                    {
                        timeleft = TimeSpan.Zero;
                    }

                    string downloadClientName = null;
                    var indexer = _indexerFactory.Find(pendingRelease.Release.IndexerId);

                    if (indexer is { DownloadClientId: > 0 })
                    {
                        var downloadClient = _downloadClientFactory.Find(indexer.DownloadClientId);

                        downloadClientName = downloadClient?.Name;
                    }

                    var queue = new Queue.Queue
                    {
                        Id = GetQueueId(pendingRelease, work),
                        Researcher = pendingRelease.RemoteWork.Researcher,
                        Work = work,
                        Quality = pendingRelease.RemoteWork.ParsedWorkInfo.Quality,
                        Title = pendingRelease.Title,
                        Size = pendingRelease.RemoteWork.Release.Size,
                        Sizeleft = pendingRelease.RemoteWork.Release.Size,
                        RemoteWork = pendingRelease.RemoteWork,
                        Timeleft = timeleft,
                        EstimatedCompletionTime = ect,
                        Status = pendingRelease.Reason.ToString(),
                        Protocol = pendingRelease.RemoteWork.Release.DownloadProtocol,
                        Indexer = pendingRelease.RemoteWork.Release.Indexer,
                        DownloadClient = downloadClientName
                    };

                    queued.Add(queue);
                }
            }

            //Return best quality release for each work
            var deduped = queued.GroupBy(q => q.Work.Id).Select(g =>
            {
                var researcher = g.First().Researcher;

                return g.OrderByDescending(e => e.Quality, new QualityModelComparer(researcher.QualityProfile))
                        .ThenBy(q => PrioritizeDownloadProtocol(q.Researcher, q.Protocol))
                        .First();
            });

            return deduped.ToList();
        }

        public Queue.Queue FindPendingQueueItem(int queueId)
        {
            return GetPendingQueue().SingleOrDefault(p => p.Id == queueId);
        }

        public void RemovePendingQueueItems(int queueId)
        {
            var targetItem = FindPendingRelease(queueId);
            var researcherReleases = _repository.AllByResearcherId(targetItem.ResearcherId);

            var releasesToRemove = researcherReleases.Where(
                c => c.ParsedWorkInfo.WorkTitle == targetItem.ParsedWorkInfo.WorkTitle);

            _repository.DeleteMany(releasesToRemove.Select(c => c.Id));
        }

        public RemoteWork OldestPendingRelease(int researcherId, int[] workIds)
        {
            var researcherReleases = GetPendingReleases(researcherId);

            return researcherReleases.Select(r => r.RemoteWork)
                                 .Where(r => r.Works.Select(e => e.Id).Intersect(workIds).Any())
                                 .MaxBy(p => p.Release.AgeHours);
        }

        private ILookup<int, PendingRelease> CreateWorkLookup(IEnumerable<PendingRelease> alreadyPending)
        {
            return alreadyPending.SelectMany(v => v.RemoteWork.Works
                                                   .Select(d => new { Book = d, PendingRelease = v }))
                                 .ToLookup(v => v.Book.Id, v => v.PendingRelease);
        }

        private List<ReleaseInfo> FilterBlockedIndexers(List<ReleaseInfo> releases)
        {
            var blockedIndexers = new HashSet<int>(_indexerStatusService.GetBlockedProviders().Select(v => v.ProviderId));

            return releases.Where(release => !blockedIndexers.Contains(release.IndexerId)).ToList();
        }

        private List<PendingRelease> GetPendingReleases()
        {
            return IncludeRemoteWorks(_repository.All().ToList());
        }

        private List<PendingRelease> GetPendingReleases(int researcherId)
        {
            return IncludeRemoteWorks(_repository.AllByResearcherId(researcherId).ToList());
        }

        private List<PendingRelease> IncludeRemoteWorks(List<PendingRelease> releases, Dictionary<string, RemoteWork> knownRemoteWorks = null)
        {
            var result = new List<PendingRelease>();

            var researcherMap = new Dictionary<int, Researcher>();

            if (knownRemoteWorks != null)
            {
                foreach (var researcher in knownRemoteWorks.Values.Select(v => v.Researcher))
                {
                    if (!researcherMap.ContainsKey(researcher.Id))
                    {
                        researcherMap[researcher.Id] = researcher;
                    }
                }
            }

            foreach (var researcher in _researcherService.GetResearchers(releases.Select(v => v.ResearcherId).Distinct().Where(v => !researcherMap.ContainsKey(v))))
            {
                researcherMap[researcher.Id] = researcher;
            }

            foreach (var release in releases)
            {
                var researcher = researcherMap.GetValueOrDefault(release.ResearcherId);

                // Just in case the researcher was removed, but wasn't cleaned up yet (housekeeper will clean it up)
                if (researcher == null)
                {
                    return null;
                }

                List<Work> works;

                if (knownRemoteWorks != null && knownRemoteWorks.TryGetValue(release.Release.Title, out var knownRemoteWork))
                {
                    works = knownRemoteWork.Works;
                }
                else
                {
                    works = _parsingService.GetWorks(release.ParsedWorkInfo, researcher);
                }

                release.RemoteWork = new RemoteWork
                {
                    Researcher = researcher,
                    Works = works,
                    ReleaseSource = release.AdditionalInfo?.ReleaseSource ?? ReleaseSourceType.Unknown,
                    ParsedWorkInfo = release.ParsedWorkInfo,
                    Release = release.Release
                };

                _aggregationService.Augment(release.RemoteWork);
                release.RemoteWork.CustomFormats = _formatCalculator.ParseCustomFormat(release.RemoteWork, release.Release.Size);

                result.Add(release);
            }

            return result;
        }

        private void Insert(DownloadDecision decision, PendingReleaseReason reason)
        {
            _repository.Insert(new PendingRelease
            {
                ResearcherId = decision.RemoteWork.Researcher.Id,
                ParsedWorkInfo = decision.RemoteWork.ParsedWorkInfo,
                Release = decision.RemoteWork.Release,
                Title = decision.RemoteWork.Release.Title,
                Added = DateTime.UtcNow,
                Reason = reason,
                AdditionalInfo = new PendingReleaseAdditionalInfo
                {
                    ReleaseSource = decision.RemoteWork.ReleaseSource
                }
            });

            _eventAggregator.PublishEvent(new PendingReleasesUpdatedEvent());
        }

        private void Delete(PendingRelease pendingRelease)
        {
            _repository.Delete(pendingRelease);
            _eventAggregator.PublishEvent(new PendingReleasesUpdatedEvent());
        }

        private int GetDelay(RemoteWork remoteWork)
        {
            var delayProfile = _delayProfileService.AllForTags(remoteWork.Researcher.Tags).OrderBy(d => d.Order).First();
            var delay = delayProfile.GetProtocolDelay(remoteWork.Release.DownloadProtocol);
            var minimumAge = _configService.MinimumAge;

            return new[] { delay, minimumAge }.Max();
        }

        private void RemoveGrabbed(RemoteWork remoteWork)
        {
            var pendingReleases = GetPendingReleases(remoteWork.Researcher.Id);
            var workIds = remoteWork.Works.Select(e => e.Id);

            var existingReports = pendingReleases.Where(r => r.RemoteWork.Works.Select(e => e.Id)
                                                             .Intersect(workIds)
                                                             .Any())
                                                             .ToList();

            if (existingReports.Empty())
            {
                return;
            }

            var profile = remoteWork.Researcher.QualityProfile.Value;

            foreach (var existingReport in existingReports)
            {
                var compare = new QualityModelComparer(profile).Compare(remoteWork.ParsedWorkInfo.Quality,
                                                                        existingReport.RemoteWork.ParsedWorkInfo.Quality);

                //Only remove lower/equal quality pending releases
                //It is safer to retry these releases on the next round than remove it and try to re-add it (if its still in the feed)
                if (compare >= 0)
                {
                    _logger.Debug("Removing previously pending release, as it was grabbed.");
                    Delete(existingReport);
                }
            }
        }

        private void RemoveRejected(List<DownloadDecision> rejected)
        {
            _logger.Debug("Removing failed releases from pending");
            var pending = GetPendingReleases();

            foreach (var rejectedRelease in rejected)
            {
                var matching = pending.Where(MatchingReleasePredicate(rejectedRelease.RemoteWork.Release));

                foreach (var pendingRelease in matching)
                {
                    _logger.Debug("Removing previously pending release, as it has now been rejected.");
                    Delete(pendingRelease);
                }
            }
        }

        private PendingRelease FindPendingRelease(int queueId)
        {
            return GetPendingReleases().First(p => p.RemoteWork.Works.Any(e => queueId == GetQueueId(p, e)));
        }

        private int GetQueueId(PendingRelease pendingRelease, Work work)
        {
            return HashConverter.GetHashInt31(string.Format("pending-{0}-book{1}", pendingRelease.Id, work.Id));
        }

        private int PrioritizeDownloadProtocol(Researcher researcher, DownloadProtocol downloadProtocol)
        {
            var delayProfile = _delayProfileService.BestForTags(researcher.Tags);

            if (downloadProtocol == delayProfile.PreferredProtocol)
            {
                return 0;
            }

            return 1;
        }

        public void Handle(ResearcherDeletedEvent message)
        {
            _repository.DeleteByResearcherId(message.Researcher.Id);
        }

        public void Handle(WorkGrabbedEvent message)
        {
            RemoveGrabbed(message.Work);
        }

        public void Handle(RssSyncCompleteEvent message)
        {
            RemoveRejected(message.ProcessedDecisions.Rejected);
        }

        private static Func<PendingRelease, bool> MatchingReleasePredicate(ReleaseInfo release)
        {
            return p => p.Title == release.Title &&
                        p.Release.PublishDate == release.PublishDate &&
                        p.Release.Indexer == release.Indexer;
        }
    }
}
