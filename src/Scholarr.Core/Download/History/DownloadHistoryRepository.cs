using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Download.History
{
    public interface IDownloadHistoryRepository : IBasicRepository<DownloadHistory>
    {
        List<DownloadHistory> FindByDownloadId(string downloadId);
        void DeleteByResearcherId(int researcherId);
    }

    public class DownloadHistoryRepository : BasicRepository<DownloadHistory>, IDownloadHistoryRepository
    {
        public DownloadHistoryRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<DownloadHistory> FindByDownloadId(string downloadId)
        {
            return Query(h => h.DownloadId == downloadId)
                .OrderByDescending(h => h.Date)
                .ToList();
        }

        public void DeleteByResearcherId(int researcherId)
        {
            Delete(r => r.ResearcherId == researcherId);
        }
    }
}
