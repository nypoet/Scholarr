using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Extras.Files;
using Scholarr.Core.MediaCover;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Extras
{
    public interface IExtraService
    {
        void ImportTrack(LocalWork localWork, WorkFile workFile, bool isReadOnly);
    }

    public class ExtraService : IExtraService,
                                IHandle<MediaCoversUpdatedEvent>,
                                IHandle<TrackFolderCreatedEvent>,
                                IHandle<ResearcherRenamedEvent>
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly List<IManageExtraFiles> _extraFileManagers;
        private readonly Logger _logger;

        public ExtraService(IMediaFileService mediaFileService,
                            IWorkVersionService workVersionService,
                            IDiskProvider diskProvider,
                            IConfigService configService,
                            IEnumerable<IManageExtraFiles> extraFileManagers,
                            Logger logger)
        {
            _mediaFileService = mediaFileService;
            _workVersionService = workVersionService;
            _diskProvider = diskProvider;
            _configService = configService;
            _extraFileManagers = extraFileManagers.OrderBy(e => e.Order).ToList();
            _logger = logger;
        }

        public void ImportTrack(LocalWork localWork, WorkFile workFile, bool isReadOnly)
        {
            ImportExtraFiles(localWork, workFile, isReadOnly);

            CreateAfterImport(localWork.Researcher, workFile);
        }

        public void ImportExtraFiles(LocalWork localWork, WorkFile workFile, bool isReadOnly)
        {
            if (!_configService.ImportExtraFiles)
            {
                return;
            }

            var sourcePath = localWork.Path;
            var sourceFolder = _diskProvider.GetParentFolder(sourcePath);
            var sourceFileName = Path.GetFileNameWithoutExtension(sourcePath);
            var files = _diskProvider.GetFiles(sourceFolder, false);

            var wantedExtensions = _configService.ExtraFileExtensions.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                                     .Select(e => e.Trim(' ', '.'))
                                                                     .ToList();

            var matchingFilenames = files.Where(f => Path.GetFileNameWithoutExtension(f).StartsWith(sourceFileName, StringComparison.InvariantCultureIgnoreCase)).ToList();
            var filteredFilenames = new List<string>();
            var hasNfo = false;

            foreach (var matchingFilename in matchingFilenames)
            {
                // Filter out duplicate NFO files
                if (matchingFilename.EndsWith(".nfo", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (hasNfo)
                    {
                        continue;
                    }

                    hasNfo = true;
                }

                filteredFilenames.Add(matchingFilename);
            }

            foreach (var matchingFilename in filteredFilenames)
            {
                var matchingExtension = wantedExtensions.FirstOrDefault(e => matchingFilename.EndsWith(e));

                if (matchingExtension == null)
                {
                    continue;
                }

                try
                {
                    foreach (var extraFileManager in _extraFileManagers)
                    {
                        var extension = Path.GetExtension(matchingFilename);
                        var extraFile = extraFileManager.Import(localWork.Researcher, workFile, matchingFilename, extension, isReadOnly);

                        if (extraFile != null)
                        {
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Failed to import extra file: {0}", matchingFilename);
                }
            }
        }

        private void CreateAfterImport(Researcher researcher, WorkFile workFile)
        {
            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.CreateAfterWorkImport(researcher, workFile);
            }
        }

        public void Handle(MediaCoversUpdatedEvent message)
        {
            var researcher = message.Researcher;

            var workFiles = GetWorkFiles(researcher.Id);

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.CreateAfterResearcherScan(researcher, workFiles);
            }
        }

        public void Handle(TrackFolderCreatedEvent message)
        {
            var researcher = message.Researcher;
            var workVersion = _workVersionService.GetWorkVersion(message.WorkFile.EditionId);

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.CreateAfterWorkImport(researcher, workVersion.Work.Value, message.ResearcherFolder, message.WorkFolder);
            }
        }

        public void Handle(ResearcherRenamedEvent message)
        {
            var researcher = message.Researcher;
            var workFiles = GetWorkFiles(researcher.Id);

            foreach (var extraFileManager in _extraFileManagers)
            {
                extraFileManager.MoveFilesAfterRename(researcher, workFiles);
            }
        }

        private List<WorkFile> GetWorkFiles(int researcherId)
        {
            return _mediaFileService.GetFilesByResearcher(researcherId);
        }
    }
}
