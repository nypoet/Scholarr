using System.Collections.Generic;
using NLog;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Specifications
{
    public class CloseWorkMatchSpecification : IImportDecisionEngineSpecification<LocalWorkVersion>
    {
        private const double _workThreshold = 0.20;
        private readonly Logger _logger;

        public CloseWorkMatchSpecification(Logger logger)
        {
            _logger = logger;
        }

        public Decision IsSatisfiedBy(LocalWorkVersion item, DownloadClientItem downloadClientItem)
        {
            double dist;
            string reasons;

            // The download client fetched this exact copy (Direct, #64): no need to guess from the
            // file's metadata, which for PDFs is often missing or the publisher's
            if (item.WorkVersion != null && downloadClientItem?.VersionId == item.WorkVersion.Id)
            {
                _logger.Debug("Accepting {0}: the download is of this Version", item);
                return Decision.Accept();
            }

            // strict when a new download
            if (item.NewDownload)
            {
                dist = item.Distance.NormalizedDistance();
                reasons = item.Distance.Reasons;
                if (dist > _workThreshold)
                {
                    _logger.Debug($"Book match is not close enough: {dist} vs {_workThreshold} {reasons}. Skipping {item}");
                    return Decision.Reject($"Book match is not close enough: {1 - dist:P1} vs {1 - _workThreshold:P0} {reasons}");
                }
            }

            // otherwise importing existing files in library
            else
            {
                // get work distance ignoring whether tracks are missing
                dist = item.Distance.NormalizedDistanceExcluding(new List<string> { "missing_tracks", "unmatched_tracks" });
                reasons = item.Distance.Reasons;
                if (dist > _workThreshold)
                {
                    _logger.Debug($"Book match is not close enough: {dist} vs {_workThreshold} {reasons}. Skipping {item}");
                    return Decision.Reject($"Book match is not close enough: {1 - dist:P1} vs {1 - _workThreshold:P0} {reasons}");
                }
            }

            _logger.Debug($"Accepting release {item}: dist {dist} vs {_workThreshold} {reasons}");
            return Decision.Accept();
        }
    }
}
