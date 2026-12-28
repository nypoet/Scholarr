using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;
using Scholarr.Common.Http.Egress;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Extras.Files;
using Scholarr.Core.Extras.Metadata.Files;
using Scholarr.Core.Extras.Others;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Extras.Metadata
{
    public class MetadataService : ExtraFileManager<MetadataFile>
    {
        private readonly IMetadataFactory _metadataFactory;
        private readonly ICleanMetadataService _cleanMetadataService;
        private readonly IRecycleBinProvider _recycleBinProvider;
        private readonly IOtherExtraFileRenamer _otherExtraFileRenamer;
        private readonly IDiskTransferService _diskTransferService;
        private readonly IDiskProvider _diskProvider;
        private readonly ISafeHttpClient _httpClient;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;
        private readonly IMetadataFileService _metadataFileService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MetadataService(IConfigService configService,
                               IDiskProvider diskProvider,
                               IDiskTransferService diskTransferService,
                               IRecycleBinProvider recycleBinProvider,
                               IOtherExtraFileRenamer otherExtraFileRenamer,
                               IMetadataFactory metadataFactory,
                               ICleanMetadataService cleanMetadataService,
                               ISafeHttpClient httpClient,
                               IMediaFileAttributeService mediaFileAttributeService,
                               IMetadataFileService metadataFileService,
                               IWorkService workService,
                               Logger logger)
            : base(configService, diskProvider, diskTransferService, logger)
        {
            _metadataFactory = metadataFactory;
            _cleanMetadataService = cleanMetadataService;
            _otherExtraFileRenamer = otherExtraFileRenamer;
            _recycleBinProvider = recycleBinProvider;
            _diskTransferService = diskTransferService;
            _diskProvider = diskProvider;
            _httpClient = httpClient;
            _mediaFileAttributeService = mediaFileAttributeService;
            _metadataFileService = metadataFileService;
            _workService = workService;
            _logger = logger;
        }

        public override int Order => 0;

        public override IEnumerable<ExtraFile> CreateAfterResearcherScan(Researcher researcher, List<WorkFile> workFiles)
        {
            var metadataFiles = _metadataFileService.GetFilesByResearcher(researcher.Id);
            _cleanMetadataService.Clean(researcher);

            if (!_diskProvider.FolderExists(researcher.Path))
            {
                _logger.Info("Researcher folder does not exist, skipping metadata creation");
                return Enumerable.Empty<MetadataFile>();
            }

            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                var consumerFiles = GetMetadataFilesForConsumer(consumer, metadataFiles);

                files.AddIfNotNull(ProcessResearcherMetadata(consumer, researcher, consumerFiles));
                files.AddRange(ProcessResearcherImages(consumer, researcher, consumerFiles));

                foreach (var workFile in workFiles)
                {
                    files.AddIfNotNull(ProcessWorkMetadata(consumer, researcher, workFile, consumerFiles));
                }
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, WorkFile workFile)
        {
            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                files.AddIfNotNull(ProcessWorkMetadata(consumer, researcher, workFile, new List<MetadataFile>()));
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, Work work, string researcherFolder, string workFolder)
        {
            var metadataFiles = _metadataFileService.GetFilesByResearcher(researcher.Id);

            if (researcherFolder.IsNullOrWhiteSpace() && workFolder.IsNullOrWhiteSpace())
            {
                return new List<MetadataFile>();
            }

            var files = new List<MetadataFile>();

            foreach (var consumer in _metadataFactory.Enabled())
            {
                var consumerFiles = GetMetadataFilesForConsumer(consumer, metadataFiles);

                if (researcherFolder.IsNotNullOrWhiteSpace())
                {
                    files.AddIfNotNull(ProcessResearcherMetadata(consumer, researcher, consumerFiles));
                    files.AddRange(ProcessResearcherImages(consumer, researcher, consumerFiles));
                }
            }

            _metadataFileService.Upsert(files);

            return files;
        }

        public override IEnumerable<ExtraFile> MoveFilesAfterRename(Researcher researcher, List<WorkFile> workFiles)
        {
            var metadataFiles = _metadataFileService.GetFilesByResearcher(researcher.Id);
            var movedFiles = new List<MetadataFile>();
            var distinctTrackFilePaths = workFiles.DistinctBy(s => Path.GetDirectoryName(s.Path)).ToList();

            // TODO: Move EpisodeImage and EpisodeMetadata metadata files, instead of relying on consumers to do it
            // (Xbmc's EpisodeImage is more than just the extension)
            foreach (var consumer in _metadataFactory.GetAvailableProviders())
            {
                foreach (var filePath in distinctTrackFilePaths)
                {
                    var metadataFilesForConsumer = GetMetadataFilesForConsumer(consumer, metadataFiles)
                        .Where(m => m.WorkId == filePath.WorkVersion.Value.WorkId)
                        .Where(m => m.Type == MetadataType.WorkImage || m.Type == MetadataType.WorkMetadata)
                        .ToList();

                    foreach (var metadataFile in metadataFilesForConsumer)
                    {
                        var newFileName = consumer.GetFilenameAfterMove(researcher, Path.GetDirectoryName(filePath.Path), metadataFile);
                        var existingFileName = Path.Combine(researcher.Path, metadataFile.RelativePath);

                        if (newFileName.PathNotEquals(existingFileName))
                        {
                            try
                            {
                                _diskProvider.MoveFile(existingFileName, newFileName);
                                metadataFile.RelativePath = researcher.Path.GetRelativePath(newFileName);
                                movedFiles.Add(metadataFile);
                            }
                            catch (Exception ex)
                            {
                                _logger.Warn(ex, "Unable to move metadata file after rename: {0}", existingFileName);
                            }
                        }
                    }
                }

                foreach (var workFile in workFiles)
                {
                    var metadataFilesForConsumer = GetMetadataFilesForConsumer(consumer, metadataFiles).Where(m => m.WorkFileId == workFile.Id).ToList();

                    foreach (var metadataFile in metadataFilesForConsumer)
                    {
                        var newFileName = consumer.GetFilenameAfterMove(researcher, workFile, metadataFile);
                        var existingFileName = Path.Combine(researcher.Path, metadataFile.RelativePath);

                        if (newFileName.PathNotEquals(existingFileName))
                        {
                            try
                            {
                                _diskProvider.MoveFile(existingFileName, newFileName);
                                metadataFile.RelativePath = researcher.Path.GetRelativePath(newFileName);
                                movedFiles.Add(metadataFile);
                            }
                            catch (Exception ex)
                            {
                                _logger.Warn(ex, "Unable to move metadata file after rename: {0}", existingFileName);
                            }
                        }
                    }
                }
            }

            _metadataFileService.Upsert(movedFiles);

            return movedFiles;
        }

        public override ExtraFile Import(Researcher researcher, WorkFile workFile, string path, string extension, bool readOnly)
        {
            return null;
        }

        private List<MetadataFile> GetMetadataFilesForConsumer(IMetadata consumer, List<MetadataFile> researcherMetadata)
        {
            return researcherMetadata.Where(c => c.Consumer == consumer.GetType().Name).ToList();
        }

        private MetadataFile ProcessResearcherMetadata(IMetadata consumer, Researcher researcher, List<MetadataFile> existingMetadataFiles)
        {
            var researcherMetadata = consumer.ResearcherMetadata(researcher);

            if (researcherMetadata == null)
            {
                return null;
            }

            var hash = researcherMetadata.Contents.SHA256Hash();

            var metadata = GetMetadataFile(researcher, existingMetadataFiles, e => e.Type == MetadataType.ResearcherMetadata) ??
                               new MetadataFile
                               {
                                   ResearcherId = researcher.Id,
                                   Consumer = consumer.GetType().Name,
                                   Type = MetadataType.ResearcherMetadata
                               };

            if (hash == metadata.Hash)
            {
                if (researcherMetadata.RelativePath != metadata.RelativePath)
                {
                    metadata.RelativePath = researcherMetadata.RelativePath;

                    return metadata;
                }

                return null;
            }

            var fullPath = Path.Combine(researcher.Path, researcherMetadata.RelativePath);

            _otherExtraFileRenamer.RenameOtherExtraFile(researcher, fullPath);

            _logger.Debug("Writing Researcher Metadata to: {0}", fullPath);
            SaveMetadataFile(fullPath, researcherMetadata.Contents);

            metadata.Hash = hash;
            metadata.RelativePath = researcherMetadata.RelativePath;
            metadata.Extension = Path.GetExtension(fullPath);

            return metadata;
        }

        private MetadataFile ProcessWorkMetadata(IMetadata consumer, Researcher researcher, WorkFile workFile, List<MetadataFile> existingMetadataFiles)
        {
            var trackMetadata = consumer.WorkMetadata(researcher, workFile);

            if (trackMetadata == null)
            {
                return null;
            }

            var fullPath = Path.Combine(researcher.Path, trackMetadata.RelativePath);

            _otherExtraFileRenamer.RenameOtherExtraFile(researcher, fullPath);

            var existingMetadata = GetMetadataFile(researcher, existingMetadataFiles, c => c.Type == MetadataType.WorkMetadata &&
                                                                                  c.WorkFileId == workFile.Id);

            if (existingMetadata != null)
            {
                var existingFullPath = Path.Combine(researcher.Path, existingMetadata.RelativePath);
                if (fullPath.PathNotEquals(existingFullPath))
                {
                    _diskTransferService.TransferFile(existingFullPath, fullPath, TransferMode.Move);
                    existingMetadata.RelativePath = trackMetadata.RelativePath;
                }
            }

            var hash = trackMetadata.Contents.SHA256Hash();

            var metadata = existingMetadata ??
                           new MetadataFile
                           {
                               ResearcherId = researcher.Id,
                               WorkId = workFile.WorkVersion.Value.WorkId,
                               WorkFileId = workFile.Id,
                               Consumer = consumer.GetType().Name,
                               Type = MetadataType.WorkMetadata,
                               RelativePath = trackMetadata.RelativePath,
                               Extension = Path.GetExtension(fullPath)
                           };

            if (hash == metadata.Hash)
            {
                return null;
            }

            _logger.Debug("Writing File Metadata to: {0}", fullPath);
            SaveMetadataFile(fullPath, trackMetadata.Contents);

            metadata.Hash = hash;

            return metadata;
        }

        private List<MetadataFile> ProcessResearcherImages(IMetadata consumer, Researcher researcher, List<MetadataFile> existingMetadataFiles)
        {
            var result = new List<MetadataFile>();

            foreach (var image in consumer.ResearcherImages(researcher))
            {
                var fullPath = Path.Combine(researcher.Path, image.RelativePath);

                if (_diskProvider.FileExists(fullPath))
                {
                    _logger.Debug("Researcher image already exists: {0}", fullPath);
                    continue;
                }

                _otherExtraFileRenamer.RenameOtherExtraFile(researcher, fullPath);

                var metadata = GetMetadataFile(researcher, existingMetadataFiles, c => c.Type == MetadataType.ResearcherImage &&
                                                                              c.RelativePath == image.RelativePath) ??
                               new MetadataFile
                               {
                                   ResearcherId = researcher.Id,
                                   Consumer = consumer.GetType().Name,
                                   Type = MetadataType.ResearcherImage,
                                   RelativePath = image.RelativePath,
                                   Extension = Path.GetExtension(fullPath)
                               };

                DownloadImage(researcher, image);

                result.Add(metadata);
            }

            return result;
        }

        private void DownloadImage(Researcher researcher, ImageFileResult image)
        {
            var fullPath = Path.Combine(researcher.Path, image.RelativePath);
            var downloaded = true;

            try
            {
                if (image.Url.StartsWith("http"))
                {
                    // Image links come from metadata, so they go through the safe downloader (#63)
                    Task.Run(() => _httpClient.DownloadFileAsync(image.Url, fullPath)).GetAwaiter().GetResult();
                }
                else if (_diskProvider.FileExists(image.Url))
                {
                    _diskProvider.CopyFile(image.Url, fullPath);
                }
                else
                {
                    downloaded = false;
                }

                if (downloaded)
                {
                    _mediaFileAttributeService.SetFilePermissions(fullPath);
                }
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex, "Couldn't download image {0} for {1}. {2}", image.Url, researcher, ex.Message);
            }
            catch (WebException ex)
            {
                _logger.Warn(ex, "Couldn't download image {0} for {1}. {2}", image.Url, researcher, ex.Message);
            }
            catch (SafeDownloadException ex)
            {
                _logger.Warn("Couldn't download an image for {0}. {1}", researcher, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't download image {0} for {1}", image.Url, researcher);
            }
        }

        private void SaveMetadataFile(string path, string contents)
        {
            _diskProvider.WriteAllText(path, contents);
            _mediaFileAttributeService.SetFilePermissions(path);
        }

        private MetadataFile GetMetadataFile(Researcher researcher, List<MetadataFile> existingMetadataFiles, Func<MetadataFile, bool> predicate)
        {
            var matchingMetadataFiles = existingMetadataFiles.Where(predicate).ToList();

            if (matchingMetadataFiles.Empty())
            {
                return null;
            }

            //Remove duplicate metadata files from DB and disk
            foreach (var file in matchingMetadataFiles.Skip(1))
            {
                var path = Path.Combine(researcher.Path, file.RelativePath);

                _logger.Debug("Removing duplicate Metadata file: {0}", path);

                var subfolder = _diskProvider.GetParentFolder(researcher.Path).GetRelativePath(_diskProvider.GetParentFolder(path));
                _recycleBinProvider.DeleteFile(path, subfolder);
                _metadataFileService.Delete(file.Id);
            }

            return matchingMetadataFiles.First();
        }
    }
}
