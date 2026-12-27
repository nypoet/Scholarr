using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    public interface IRefreshSeriesService
    {
        bool RefreshSeriesInfo(int researcherMetadataId, List<Series> remoteWorks, Researcher remoteData, bool forceWorkRefresh, bool forceUpdateFileTags, DateTime? lastUpdate);
    }

    public class RefreshSeriesService : RefreshEntityServiceBase<Series, SeriesWorkLink>, IRefreshSeriesService
    {
        private readonly IWorkService _workService;
        private readonly ISeriesService _seriesService;
        private readonly ISeriesWorkLinkService _linkService;
        private readonly IRefreshSeriesWorkLinkService _refreshLinkService;
        private readonly Logger _logger;

        public RefreshSeriesService(IWorkService workService,
                                    ISeriesService seriesService,
                                    ISeriesWorkLinkService linkService,
                                    IRefreshSeriesWorkLinkService refreshLinkService,
                                    IResearcherMetadataService researcherMetadataService,
                                    Logger logger)
        : base(logger, researcherMetadataService)
        {
            _workService = workService;
            _seriesService = seriesService;
            _linkService = linkService;
            _refreshLinkService = refreshLinkService;
            _logger = logger;
        }

        protected override RemoteData GetRemoteData(Series local, List<Series> remote, Researcher data)
        {
            return new RemoteData
            {
                Entity = remote.SingleOrDefault(x => x.ForeignSeriesId == local.ForeignSeriesId)
            };
        }

        protected override bool IsMerge(Series local, Series remote)
        {
            return local.ForeignSeriesId != remote.ForeignSeriesId;
        }

        protected override UpdateResult UpdateEntity(Series local, Series remote)
        {
            if (local.Equals(remote))
            {
                return UpdateResult.None;
            }

            local.UseMetadataFrom(remote);

            return UpdateResult.UpdateTags;
        }

        protected override Series GetEntityByForeignId(Series local)
        {
            return _seriesService.FindById(local.ForeignSeriesId);
        }

        protected override void SaveEntity(Series local)
        {
            // Use UpdateMany to avoid firing the work edited event
            _seriesService.UpdateMany(new List<Series> { local });
        }

        protected override void DeleteEntity(Series local, bool deleteFiles)
        {
            _logger.Trace($"Removing links for series {local} author {local.ForeignAuthorId}");
            var children = GetLocalChildren(local, null);
            _linkService.DeleteMany(children);

            if (!_linkService.GetLinksBySeries(local.Id).Any())
            {
                _logger.Trace($"Series {local} has no links remaining, removing");
                _seriesService.Delete(local.Id);
            }
        }

        protected override List<SeriesWorkLink> GetRemoteChildren(Series local, Series remote)
        {
            return remote.LinkItems;
        }

        protected override List<SeriesWorkLink> GetLocalChildren(Series entity, List<SeriesWorkLink> remoteChildren)
        {
            return _linkService.GetLinksBySeriesAndResearcher(entity.Id, entity.ForeignAuthorId);
        }

        protected override Tuple<SeriesWorkLink, List<SeriesWorkLink>> GetMatchingExistingChildren(List<SeriesWorkLink> existingChildren, SeriesWorkLink remote)
        {
            var existingChild = existingChildren.SingleOrDefault(x => x.BookId == remote.Work.Value.Id);
            var mergeChildren = new List<SeriesWorkLink>();
            return Tuple.Create(existingChild, mergeChildren);
        }

        protected override void PrepareNewChild(SeriesWorkLink child, Series entity)
        {
            child.Series = entity;
            child.SeriesId = entity.Id;
            child.BookId = child.Work.Value.Id;
        }

        protected override void PrepareExistingChild(SeriesWorkLink local, SeriesWorkLink remote, Series entity)
        {
            local.Series = entity;
            local.SeriesId = entity.Id;

            remote.Id = local.Id;
            remote.BookId = local.BookId;
            remote.SeriesId = entity.Id;
        }

        protected override void AddChildren(List<SeriesWorkLink> children)
        {
            _linkService.InsertMany(children);
        }

        protected override bool RefreshChildren(SortedChildren localChildren, List<SeriesWorkLink> remoteChildren, Researcher remoteData, bool forceChildRefresh, bool forceUpdateFileTags, DateTime? lastUpdate)
        {
            return _refreshLinkService.RefreshSeriesWorkLinkInfo(localChildren.Added, localChildren.Updated, localChildren.Merged, localChildren.Deleted, localChildren.UpToDate, remoteChildren, forceUpdateFileTags);
        }

        public bool RefreshSeriesInfo(int researcherMetadataId, List<Series> remoteSeries, Researcher remoteData, bool forceWorkRefresh, bool forceUpdateFileTags, DateTime? lastUpdate)
        {
            var updated = false;

            var existingByResearcher = _seriesService.GetByResearcherMetadataId(researcherMetadataId);
            var existingBySeries = _seriesService.FindById(remoteSeries.Select(x => x.ForeignSeriesId).ToList());
            var existing = existingByResearcher.Concat(existingBySeries).GroupBy(x => x.ForeignSeriesId).Select(x => x.First()).ToList();

            var works = _workService.GetWorksByResearcherMetadataId(researcherMetadataId);
            var workDict = works.ToDictionary(x => x.ForeignBookId);
            var links = new List<SeriesWorkLink>();

            foreach (var s in remoteData.Series.Value)
            {
                s.LinkItems.Value.ForEach(x => x.Series = s);
                links.AddRange(s.LinkItems.Value.Where(x => workDict.ContainsKey(x.Work.Value.ForeignBookId)));
            }

            var grouped = links.GroupBy(x => x.Series.Value);

            // Put in the links that go with the works we actually have
            foreach (var group in grouped)
            {
                group.Key.LinkItems = group.ToList();
            }

            remoteSeries = grouped.Select(x => x.Key).ToList();

            var toAdd = remoteSeries.ExceptBy(x => x.ForeignSeriesId, existing, x => x.ForeignSeriesId, StringComparer.Ordinal).ToList();
            var all = toAdd.Union(existing).ToList();

            _seriesService.InsertMany(toAdd);

            foreach (var item in all)
            {
                item.ForeignAuthorId = remoteData.ForeignAuthorId;
                updated |= RefreshEntityInfo(item, remoteSeries, remoteData, true, forceUpdateFileTags, null);
            }

            return updated;
        }
    }
}
