using System.Linq;
using NLog;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.MediaFiles.WorkImport.Specifications
{
    public class WorkUpgradeSpecification : IImportDecisionEngineSpecification<LocalWorkVersion>
    {
        private readonly Logger _logger;

        public WorkUpgradeSpecification(Logger logger)
        {
            _logger = logger;
        }

        public Decision IsSatisfiedBy(LocalWorkVersion item, DownloadClientItem downloadClientItem)
        {
            var qualityComparer = new QualityModelComparer(item.WorkVersion.Work.Value.Researcher.Value.QualityProfile);

            // min quality of all new tracks
            var newMinQuality = item.LocalWorks.Select(x => x.Quality).OrderBy(x => x, qualityComparer).First();
            _logger.Debug("Min quality of new files: {0}", newMinQuality);

            // get minimum quality of existing release
            // var existingQualities = currentRelease.Value.Where(x => x.TrackFileId != 0).Select(x => x.TrackFile.Value.Quality);
            // if (existingQualities.Any())
            // {
            //     var existingMinQuality = existingQualities.OrderBy(x => x, qualityComparer).First();
            //     _logger.Debug("Min quality of existing files: {0}", existingMinQuality);
            //     if (qualityComparer.Compare(existingMinQuality, newMinQuality) > 0)
            //     {
            //         _logger.Debug("This book isn't a quality upgrade for all tracks. Skipping {0}", item);
            //         return Decision.Reject("Not an upgrade for existing book file(s)");
            //     }
            // }
            return Decision.Accept();
        }
    }
}
