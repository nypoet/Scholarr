using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Api.V1.Bookshelf
{
    public class BookshelfResource
    {
        public List<BookshelfAuthorResource> Authors { get; set; }
        public MonitoringOptions MonitoringOptions { get; set; }
        public NewItemMonitorTypes? MonitorNewItems { get; set; }
    }
}
