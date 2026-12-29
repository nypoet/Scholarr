using System;
using Scholarr.Core.Datastore;

namespace Scholarr.Core.ImportLists.Zotero
{
    // An entry that a list leaves out: because it was in the collection before the list was, or for
    // a week, because it was looked up by title
    public class ZoteroListEntry : ModelBase
    {
        public int ImportListId { get; set; }

        // The entry's key in Zotero. The collection itself is kept in the same way, as
        // "users/123/COLL", to know that its entries were noted even if there were none.
        public string Key { get; set; }

        // Only for one that was looked up by title
        public DateTime? CheckedAt { get; set; }
    }
}
