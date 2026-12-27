using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Datastore;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Datastore
{
    [TestFixture]
    public class SortKeyValidationFixture : DbTest
    {
        [TestCase("amissingcolumn")]
        [TestCase("amissingtable.id")]
        [TestCase("table.table.column")]
        [TestCase("column; DROP TABLE Commands;--")]
        public void should_return_false_for_invalid_sort_key(string sortKey)
        {
            TableMapping.Mapper.IsValidSortKey(sortKey).Should().BeFalse();
        }

        [TestCase("Id")]
        [TestCase("id")]
        [TestCase("commands.id")]
        public void should_return_true_for_valid_sort_key(string sortKey)
        {
            TableMapping.Mapper.IsValidSortKey(sortKey).Should().BeTrue();
        }

        [TestCase("books.title", "Works", "Title")]
        [TestCase("Books.ForeignBookId", "Works", "ForeignWorkId")]
        [TestCase("works.title", "Works", "Title")]
        [TestCase("authorMetadata.sortName", "ResearcherMetadata", "SortName")]
        [TestCase("editions.pageCount", "WorkVersions", "PageCount")]
        public void should_find_the_column_by_its_old_and_new_name(string sortKey, string table, string column)
        {
            TableMapping.Mapper.IsValidSortKey(sortKey).Should().BeTrue();
            TableMapping.Mapper.GetSortKey(sortKey).Should().Be((table, column));
        }
    }
}
