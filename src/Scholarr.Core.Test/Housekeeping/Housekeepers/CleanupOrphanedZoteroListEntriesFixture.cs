using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Housekeeping.Housekeepers;
using Scholarr.Core.ImportLists;
using Scholarr.Core.ImportLists.Zotero;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedZoteroListEntriesFixture : DbTest<CleanupOrphanedZoteroListEntries, ZoteroListEntry>
    {
        private ImportListDefinition _importList;

        [SetUp]
        public void Setup()
        {
            _importList = Builder<ImportListDefinition>.CreateNew()
                                                 .BuildNew();
        }

        private void GivenImportList()
        {
            Db.Insert(_importList);
        }

        [Test]
        public void should_delete_orphaned_entries()
        {
            var entry = Builder<ZoteroListEntry>.CreateNew()
                                               .With(h => h.ImportListId = _importList.Id)
                                               .BuildNew();
            Db.Insert(entry);

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_entries()
        {
            GivenImportList();

            var entry = Builder<ZoteroListEntry>.CreateNew()
                                               .With(h => h.ImportListId = _importList.Id)
                                               .BuildNew();
            Db.Insert(entry);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(h => h.ImportListId == _importList.Id);
        }
    }
}
