using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Http.Extensions;

namespace Scholarr.Api.Test
{
    [TestFixture]
    public class PagingSortKeyFixture
    {
        [TestCase("Works.Id", "Books.Id")]
        [TestCase("books.title", "books.title")]
        [TestCase("date", "date")]
        public void v1_should_get_its_own_name_for_the_sort_key(string used, string sent)
        {
            var spec = new PagingSpec<Work> { SortKey = used, Records = new List<Work>() };

            spec.ApplyToPage(s => s, w => w.Id).SortKey.Should().Be(sent);
        }
    }
}
