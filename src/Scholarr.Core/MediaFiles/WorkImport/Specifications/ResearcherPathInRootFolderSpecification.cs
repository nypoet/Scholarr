using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.MediaFiles.WorkImport.Specifications
{
    public class ResearcherPathInRootFolderSpecification : IImportDecisionEngineSpecification<LocalWorkVersion>
    {
        private readonly IRootFolderService _rootFolderService;
        private readonly Logger _logger;

        public ResearcherPathInRootFolderSpecification(IRootFolderService rootFolderService,
                                                   Logger logger)
        {
            _rootFolderService = rootFolderService;
            _logger = logger;
        }

        public Decision IsSatisfiedBy(LocalWorkVersion item, DownloadClientItem downloadClientItem)
        {
            // Prevent imports to researchers that are no longer inside a root folder Scholarr manages
            var researcher = item.WorkVersion.Work.Value.Researcher.Value;

            // a new researcher will have empty path, and will end up having path assinged based on file location
            var pathToCheck = researcher.Path.IsNotNullOrWhiteSpace() ? researcher.Path : item.LocalWorks.First().Path.GetParentPath();

            if (_rootFolderService.GetBestRootFolder(pathToCheck) == null)
            {
                _logger.Warn($"Destination folder {pathToCheck} not in a Root Folder, skipping import");
                return Decision.Reject($"Destination folder {pathToCheck} is not in a Root Folder");
            }

            return Decision.Accept();
        }
    }
}
