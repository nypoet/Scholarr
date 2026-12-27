using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Books
{
    public interface IRefreshWorkVersionService
    {
        bool RefreshWorkVersionInfo(List<WorkVersion> add, List<WorkVersion> update, List<Tuple<WorkVersion, WorkVersion>> merge, List<WorkVersion> delete, List<WorkVersion> upToDate, List<WorkVersion> remoteWorkVersions, bool forceUpdateFileTags);
    }

    public class RefreshWorkVersionService : IRefreshWorkVersionService
    {
        private readonly IWorkVersionService _workVersionService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public RefreshWorkVersionService(IWorkVersionService workVersionService,
            IMediaFileService mediaFileService,
            Logger logger)
        {
            _workVersionService = workVersionService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public bool RefreshWorkVersionInfo(List<WorkVersion> add, List<WorkVersion> update, List<Tuple<WorkVersion, WorkVersion>> merge, List<WorkVersion> delete, List<WorkVersion> upToDate, List<WorkVersion> remoteWorkVersions, bool forceUpdateFileTags)
        {
            var updateList = new List<WorkVersion>();

            // for versions that need updating, just grab the remote version and set db ids
            foreach (var workVersion in update)
            {
                var remoteWorkVersion = remoteWorkVersions.Single(e => e.ForeignEditionId == workVersion.ForeignEditionId);
                workVersion.UseMetadataFrom(remoteWorkVersion);

                // make sure title is not null
                workVersion.Title = workVersion.Title ?? "Unknown";
                updateList.Add(workVersion);
            }

            MoveFilesOffDeletedWorkVersions(delete, upToDate.Concat(add).Concat(updateList).ToList());
            _workVersionService.DeleteMany(delete.Concat(merge.Select(x => x.Item1)).ToList());
            _workVersionService.UpdateMany(updateList);

            return add.Any() || delete.Any() || updateList.Any() || merge.Any();
        }

        // A copy that is no longer listed keeps no files (#62): they move to a remaining copy with
        // the same landing page, otherwise to the monitored one. This also moves files off the
        // single Version, keyed by the work, that every work had before #62.
        private void MoveFilesOffDeletedWorkVersions(List<WorkVersion> delete, List<WorkVersion> remaining)
        {
            if (!remaining.Any())
            {
                return;
            }

            foreach (var workVersion in delete.Where(e => e.Id > 0))
            {
                var files = _mediaFileService.GetFilesByWorkVersion(workVersion.Id);

                if (!files.Any())
                {
                    continue;
                }

                var urls = workVersion.Links.Select(l => l.Url).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var target = remaining.FirstOrDefault(e => e.Links.Any(l => urls.Contains(l.Url))) ??
                             remaining.FirstOrDefault(e => e.Monitored) ??
                             remaining.First();

                _logger.Debug("Moving {0} files from {1} to {2}", files.Count, workVersion, target);
                files.ForEach(f => f.EditionId = target.Id);
                _mediaFileService.Update(files);
            }
        }
    }
}
