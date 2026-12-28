using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Queue;

namespace Scholarr.Core.IndexerSearch
{
    internal class WorkSearchService : IExecute<WorkSearchCommand>,
                               IExecute<MissingWorkSearchCommand>,
                               IExecute<CutoffUnmetWorkSearchCommand>
    {
        private readonly ISearchForReleases _releaseSearchService;
        private readonly IWorkService _workService;
        private readonly IWorkCutoffService _workCutoffService;
        private readonly IQueueService _queueService;
        private readonly IProcessDownloadDecisions _processDownloadDecisions;
        private readonly Logger _logger;

        public WorkSearchService(ISearchForReleases releaseSearchService,
            IWorkService workService,
            IWorkCutoffService workCutoffService,
            IQueueService queueService,
            IProcessDownloadDecisions processDownloadDecisions,
            Logger logger)
        {
            _releaseSearchService = releaseSearchService;
            _workService = workService;
            _workCutoffService = workCutoffService;
            _queueService = queueService;
            _processDownloadDecisions = processDownloadDecisions;
            _logger = logger;
        }

        private async Task SearchForBulkWorks(List<Work> works, bool userInvokedSearch)
        {
            _logger.ProgressInfo("Searching for missing works: {0}", works.Count);
            var downloadedCount = 0;

            foreach (var work in works.OrderBy(a => a.LastSearchTime ?? DateTime.MinValue))
            {
                List<DownloadDecision> decisions;

                try
                {
                    decisions = await _releaseSearchService.WorkSearch(work.Id, false, userInvokedSearch, false);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unable to search for book: [{0}]", work);
                    continue;
                }

                var processed = await _processDownloadDecisions.ProcessDecisions(decisions);

                downloadedCount += processed.Grabbed.Count;
            }

            _logger.ProgressInfo("Search completed. Works: {0}, reports downloaded: {1}", works.Count, downloadedCount);
        }

        public void Execute(WorkSearchCommand message)
        {
            foreach (var workId in message.WorkIds)
            {
                var decisions = _releaseSearchService.WorkSearch(workId, false, message.Trigger == CommandTrigger.Manual, false).GetAwaiter().GetResult();
                var processed = _processDownloadDecisions.ProcessDecisions(decisions).GetAwaiter().GetResult();

                _logger.ProgressInfo("Work search completed. {0} reports downloaded.", processed.Grabbed.Count);
            }
        }

        public void Execute(MissingWorkSearchCommand message)
        {
            List<Work> works;

            if (message.ResearcherId.HasValue)
            {
                var researcherId = message.ResearcherId.Value;

                var pagingSpec = new PagingSpec<Work>
                {
                    Page = 1,
                    PageSize = 100000,
                    SortDirection = SortDirection.Ascending,
                    SortKey = "Id"
                };

                pagingSpec.FilterClauses.Add(WorkAuthorRepository.WantedSql);

                var linked = _workService.GetLinkedWorks(researcherId).Select(b => b.Id).ToHashSet();

                works = _workService.WorksWithoutFiles(pagingSpec).Records.Where(e => linked.Contains(e.Id)).ToList();
            }
            else
            {
                var pagingSpec = new PagingSpec<Work>
                {
                    Page = 1,
                    PageSize = 100000,
                    SortDirection = SortDirection.Ascending,
                    SortKey = "Id"
                };

                pagingSpec.FilterClauses.Add(WorkAuthorRepository.WantedSql);

                works = _workService.WorksWithoutFiles(pagingSpec).Records.ToList();
            }

            var queue = _queueService.GetQueue().Where(q => q.Work != null).Select(q => q.Work.Id);
            var missing = works.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkWorks(missing, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }

        public void Execute(CutoffUnmetWorkSearchCommand message)
        {
            var pagingSpec = new PagingSpec<Work>
            {
                Page = 1,
                PageSize = 100000,
                SortDirection = SortDirection.Ascending,
                SortKey = "Id"
            };

            pagingSpec.FilterClauses.Add(WorkAuthorRepository.WantedSql);

            var works = _workCutoffService.WorksWhereCutoffUnmet(pagingSpec).Records.ToList();

            var queue = _queueService.GetQueue().Where(q => q.Work != null).Select(q => q.Work.Id);
            var cutoffUnmet = works.Where(e => !queue.Contains(e.Id)).ToList();

            SearchForBulkWorks(cutoffUnmet, message.Trigger == CommandTrigger.Manual).GetAwaiter().GetResult();
        }
    }
}
