using System.Collections.Generic;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Download.Pending
{
    public interface IPendingReleaseRepository : IBasicRepository<PendingRelease>
    {
        void DeleteByResearcherId(int researcherId);
        List<PendingRelease> AllByResearcherId(int researcherId);
        List<PendingRelease> WithoutFallback();
    }

    public class PendingReleaseRepository : BasicRepository<PendingRelease>, IPendingReleaseRepository
    {
        public PendingReleaseRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public void DeleteByResearcherId(int researcherId)
        {
            Delete(x => x.ResearcherId == researcherId);
        }

        public List<PendingRelease> AllByResearcherId(int researcherId)
        {
            return Query(p => p.ResearcherId == researcherId);
        }

        public List<PendingRelease> WithoutFallback()
        {
            return Query(p => p.Reason != PendingReleaseReason.Fallback);
        }
    }
}
