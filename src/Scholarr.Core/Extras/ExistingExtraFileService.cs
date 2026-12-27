using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Core.Extras.Files;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Extras
{
    public class ExistingExtraFileService : IHandle<ResearcherScannedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskScanService _diskScanService;
        private readonly List<IImportExistingExtraFiles> _existingExtraFileImporters;
        private readonly Logger _logger;

        public ExistingExtraFileService(IDiskProvider diskProvider,
                                        IDiskScanService diskScanService,
                                        IEnumerable<IImportExistingExtraFiles> existingExtraFileImporters,
                                        Logger logger)
        {
            _diskProvider = diskProvider;
            _diskScanService = diskScanService;
            _existingExtraFileImporters = existingExtraFileImporters.OrderBy(e => e.Order).ToList();
            _logger = logger;
        }

        public void Handle(ResearcherScannedEvent message)
        {
            var researcher = message.Researcher;
            var extraFiles = new List<ExtraFile>();

            if (!_diskProvider.FolderExists(researcher.Path))
            {
                return;
            }

            _logger.Debug("Looking for existing extra files in {0}", researcher.Path);

            var filesOnDisk = _diskScanService.GetNonWorkFiles(researcher.Path);
            var possibleExtraFiles = _diskScanService.FilterPaths(researcher.Path, filesOnDisk);

            var filteredFiles = possibleExtraFiles;
            var importedFiles = new List<string>();

            foreach (var existingExtraFileImporter in _existingExtraFileImporters)
            {
                var imported = existingExtraFileImporter.ProcessFiles(researcher, filteredFiles, importedFiles);

                importedFiles.AddRange(imported.Select(f => Path.Combine(researcher.Path, f.RelativePath)));
            }

            _logger.Info("Found {0} extra files", extraFiles.Count);
        }
    }
}
