using Scholarr.Core.Datastore;

namespace Scholarr.Core.ImportLists.Zotero
{
    // An entry that a list leaves out, because it was in the collection before the list was
    public class ZoteroListEntry : ModelBase
    {
        public int ImportListId { get; set; }

        // The entry's key in Zotero. The collection itself is kept in the same way, as
        // "users/123/COLL", to know that its entries were noted even if there were none.
        public string Key { get; set; }
    }
}
