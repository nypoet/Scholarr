using System.Collections.Generic;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.ImportLists.Zotero
{
    public interface IZoteroListEntryRepository : IBasicRepository<ZoteroListEntry>
    {
        List<ZoteroListEntry> FindByList(int importListId);
    }

    public class ZoteroListEntryRepository : BasicRepository<ZoteroListEntry>, IZoteroListEntryRepository
    {
        public ZoteroListEntryRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<ZoteroListEntry> FindByList(int importListId)
        {
            return Query(e => e.ImportListId == importListId);
        }
    }
}
