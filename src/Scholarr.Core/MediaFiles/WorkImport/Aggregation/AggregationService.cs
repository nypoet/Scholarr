using System;
using System.Collections.Generic;
using System.IO;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Core.MediaFiles.WorkImport.Aggregation.Aggregators;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Aggregation
{
    public interface IAugmentingService
    {
        LocalWork Augment(LocalWork localTrack, bool otherFiles);
        LocalWorkVersion Augment(LocalWorkVersion localWork);
    }

    public class AugmentingService : IAugmentingService
    {
        private readonly IEnumerable<IAggregate<LocalWork>> _trackAugmenters;
        private readonly IEnumerable<IAggregate<LocalWorkVersion>> _workAugmenters;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public AugmentingService(IEnumerable<IAggregate<LocalWork>> trackAugmenters,
                                 IEnumerable<IAggregate<LocalWorkVersion>> workAugmenters,
                                 IDiskProvider diskProvider,
                                 Logger logger)
        {
            _trackAugmenters = trackAugmenters;
            _workAugmenters = workAugmenters;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public LocalWork Augment(LocalWork localTrack, bool otherFiles)
        {
            if (localTrack.DownloadClientWorkInfo == null &&
                localTrack.FolderTrackInfo == null &&
                localTrack.FileTrackInfo == null)
            {
                if (MediaFileExtensions.AllExtensions.Contains(Path.GetExtension(localTrack.Path)))
                {
                    throw new AugmentingFailedException("Unable to parse work info from path: {0}", localTrack.Path);
                }
            }

            localTrack.Size = _diskProvider.GetFileSize(localTrack.Path);
            localTrack.SceneName = localTrack.SceneSource ? SceneNameCalculator.GetSceneName(localTrack) : null;

            foreach (var augmenter in _trackAugmenters)
            {
                try
                {
                    augmenter.Aggregate(localTrack, otherFiles);
                }
                catch (Exception ex)
                {
                    var message = $"Unable to augment information for file: '{localTrack.Path}'. Researcher: {localTrack.Researcher} Error: {ex.Message}";

                    _logger.Warn(ex, ex.Message);
                }
            }

            return localTrack;
        }

        public LocalWorkVersion Augment(LocalWorkVersion localWork)
        {
            foreach (var augmenter in _workAugmenters)
            {
                try
                {
                    augmenter.Aggregate(localWork, false);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, ex.Message);
                }
            }

            return localWork;
        }
    }
}
