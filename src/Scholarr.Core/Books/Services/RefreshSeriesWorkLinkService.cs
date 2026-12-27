using System;
using System.Collections.Generic;
using System.Linq;
using NLog;

namespace Scholarr.Core.Books
{
    public interface IRefreshSeriesWorkLinkService
    {
        bool RefreshSeriesWorkLinkInfo(List<SeriesWorkLink> add, List<SeriesWorkLink> update, List<Tuple<SeriesWorkLink, SeriesWorkLink>> merge, List<SeriesWorkLink> delete, List<SeriesWorkLink> upToDate, List<SeriesWorkLink> remoteSeriesWorkLinks, bool forceUpdateFileTags);
    }

    public class RefreshSeriesWorkLinkService : IRefreshSeriesWorkLinkService
    {
        private readonly ISeriesWorkLinkService _seriesWorkLinkService;
        private readonly Logger _logger;

        public RefreshSeriesWorkLinkService(ISeriesWorkLinkService trackService,
                                            Logger logger)
        {
            _seriesWorkLinkService = trackService;
            _logger = logger;
        }

        public bool RefreshSeriesWorkLinkInfo(List<SeriesWorkLink> add, List<SeriesWorkLink> update, List<Tuple<SeriesWorkLink, SeriesWorkLink>> merge, List<SeriesWorkLink> delete, List<SeriesWorkLink> upToDate, List<SeriesWorkLink> remoteSeriesWorkLinks, bool forceUpdateFileTags)
        {
            var updateList = new List<SeriesWorkLink>();

            foreach (var link in update)
            {
                var remoteSeriesWorkLink = remoteSeriesWorkLinks.Single(e => e.Work.Value.Id == link.BookId);
                link.UseMetadataFrom(remoteSeriesWorkLink);

                // make sure title is not null
                updateList.Add(link);
            }

            _seriesWorkLinkService.DeleteMany(delete);
            _seriesWorkLinkService.UpdateMany(updateList);

            return add.Any() || delete.Any() || updateList.Any() || merge.Any();
        }
    }
}
