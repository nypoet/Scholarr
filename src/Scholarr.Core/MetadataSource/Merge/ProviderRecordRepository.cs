using System.Collections.Generic;
using System.Linq;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MetadataSource.Merge
{
    public interface IProviderRecordRepository : IBasicRepository<ProviderRecord>
    {
        List<ProviderRecord> Find(string provider, IEnumerable<string> identifiers);
    }

    public class ProviderRecordRepository : BasicRepository<ProviderRecord>, IProviderRecordRepository
    {
        public ProviderRecordRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<ProviderRecord> Find(string provider, IEnumerable<string> identifiers)
        {
            var results = new List<ProviderRecord>();

            foreach (var chunk in identifiers.Distinct().Chunk(500))
            {
                var batch = chunk.ToList();
                results.AddRange(Query(r => r.Provider == provider && batch.Contains(r.Identifier)));
            }

            return results;
        }
    }
}
