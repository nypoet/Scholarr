using System.Linq;
using NLog;
using Scholarr.Core.Configuration;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.MediaFiles.WorkImport.Specifications
{
    public class UpgradeSpecification : IImportDecisionEngineSpecification<LocalWork>
    {
        private readonly IConfigService _configService;
        private readonly ICustomFormatCalculationService _customFormatCalculationService;
        private readonly Logger _logger;

        public UpgradeSpecification(IConfigService configService,
                                    ICustomFormatCalculationService customFormatCalculationService,
                                    Logger logger)
        {
            _configService = configService;
            _customFormatCalculationService = customFormatCalculationService;
            _logger = logger;
        }

        public Decision IsSatisfiedBy(LocalWork item, DownloadClientItem downloadClientItem)
        {
            var files = item.Work?.WorkFiles?.Value;
            if (files == null || !files.Any())
            {
                // No existing works, skip.  This guards against new researchers not having a QualityProfile.
                return Decision.Accept();
            }

            var downloadPropersAndRepacks = _configService.DownloadPropersAndRepacks;
            var qualityComparer = new QualityModelComparer(item.Researcher.QualityProfile);

            foreach (var workFile in files)
            {
                var qualityCompare = qualityComparer.Compare(item.Quality.Quality, workFile.Quality.Quality);

                if (qualityCompare < 0)
                {
                    _logger.Debug("This file isn't a quality upgrade for all books. Skipping {0}", item.Path);
                    return Decision.Reject("Not an upgrade for existing work file(s)");
                }

                if (qualityCompare == 0 && (downloadPropersAndRepacks != ProperDownloadTypes.DoNotPrefer || item.Quality.IsArxivVersion()) &&
                    item.Quality.Revision.CompareTo(workFile.Quality.Revision) < 0)
                {
                    _logger.Debug("This file isn't a quality upgrade for all books. Skipping {0}", item.Path);
                    return Decision.Reject("Not an upgrade for existing work file(s)");
                }
            }

            return Decision.Accept();
        }
    }
}
