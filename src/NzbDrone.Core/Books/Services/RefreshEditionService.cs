using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Books
{
    public interface IRefreshEditionService
    {
        bool RefreshEditionInfo(List<Edition> add, List<Edition> update, List<Tuple<Edition, Edition>> merge, List<Edition> delete, List<Edition> upToDate, List<Edition> remoteEditions, bool forceUpdateFileTags);
    }

    public class RefreshEditionService : IRefreshEditionService
    {
        private readonly IEditionService _editionService;
        private readonly IMetadataTagService _metadataTagService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public RefreshEditionService(IEditionService editionService,
            IMetadataTagService metadataTagService,
            IMediaFileService mediaFileService,
            Logger logger)
        {
            _editionService = editionService;
            _metadataTagService = metadataTagService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public bool RefreshEditionInfo(List<Edition> add, List<Edition> update, List<Tuple<Edition, Edition>> merge, List<Edition> delete, List<Edition> upToDate, List<Edition> remoteEditions, bool forceUpdateFileTags)
        {
            var updateList = new List<Edition>();

            // for editions that need updating, just grab the remote edition and set db ids
            foreach (var edition in update)
            {
                var remoteEdition = remoteEditions.Single(e => e.ForeignEditionId == edition.ForeignEditionId);
                edition.UseMetadataFrom(remoteEdition);

                // make sure title is not null
                edition.Title = edition.Title ?? "Unknown";
                updateList.Add(edition);
            }

            MoveFilesOffDeletedEditions(delete, upToDate.Concat(add).Concat(updateList).ToList());
            _editionService.DeleteMany(delete.Concat(merge.Select(x => x.Item1)).ToList());
            _editionService.UpdateMany(updateList);

            var tagsToUpdate = updateList;
            if (forceUpdateFileTags)
            {
                _logger.Debug("Forcing tag update due to Author/Book/Edition updates");
                tagsToUpdate = updateList.Concat(upToDate).ToList();
            }

            _metadataTagService.SyncTags(tagsToUpdate);

            return add.Any() || delete.Any() || updateList.Any() || merge.Any();
        }

        // A copy that is no longer listed keeps no files (#62): they move to a remaining copy with
        // the same landing page, otherwise to the monitored one. This also moves files off the
        // single Version, keyed by the work, that every work had before #62.
        private void MoveFilesOffDeletedEditions(List<Edition> delete, List<Edition> remaining)
        {
            if (!remaining.Any())
            {
                return;
            }

            foreach (var edition in delete.Where(e => e.Id > 0))
            {
                var files = _mediaFileService.GetFilesByEdition(edition.Id);

                if (!files.Any())
                {
                    continue;
                }

                var urls = edition.Links.Select(l => l.Url).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var target = remaining.FirstOrDefault(e => e.Links.Any(l => urls.Contains(l.Url))) ??
                             remaining.FirstOrDefault(e => e.Monitored) ??
                             remaining.First();

                _logger.Debug("Moving {0} files from {1} to {2}", files.Count, edition, target);
                files.ForEach(f => f.EditionId = target.Id);
                _mediaFileService.Update(files);
            }
        }
    }
}
