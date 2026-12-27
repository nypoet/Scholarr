using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Extras.Files
{
    public interface IManageExtraFiles
    {
        int Order { get; }
        IEnumerable<ExtraFile> CreateAfterResearcherScan(Researcher researcher, List<WorkFile> workFiles);
        IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, WorkFile workFile);
        IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, Work work, string researcherFolder, string workFolder);
        IEnumerable<ExtraFile> MoveFilesAfterRename(Researcher researcher, List<WorkFile> workFiles);
        ExtraFile Import(Researcher researcher, WorkFile workFile, string path, string extension, bool readOnly);
    }

    public abstract class ExtraFileManager<TExtraFile> : IManageExtraFiles
        where TExtraFile : ExtraFile, new()
    {
        private readonly IConfigService _configService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskTransferService _diskTransferService;
        private readonly Logger _logger;

        public ExtraFileManager(IConfigService configService,
                                IDiskProvider diskProvider,
                                IDiskTransferService diskTransferService,
                                Logger logger)
        {
            _configService = configService;
            _diskProvider = diskProvider;
            _diskTransferService = diskTransferService;
            _logger = logger;
        }

        public abstract int Order { get; }
        public abstract IEnumerable<ExtraFile> CreateAfterResearcherScan(Researcher researcher, List<WorkFile> workFiles);
        public abstract IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, WorkFile workFile);
        public abstract IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, Work work, string researcherFolder, string workFolder);
        public abstract IEnumerable<ExtraFile> MoveFilesAfterRename(Researcher researcher, List<WorkFile> workFiles);
        public abstract ExtraFile Import(Researcher researcher, WorkFile workFile, string path, string extension, bool readOnly);

        protected TExtraFile ImportFile(Researcher researcher, WorkFile workFile, string path, bool readOnly, string extension, string fileNameSuffix = null)
        {
            var newFolder = Path.GetDirectoryName(workFile.Path);
            var filenameBuilder = new StringBuilder(Path.GetFileNameWithoutExtension(workFile.Path));

            if (fileNameSuffix.IsNotNullOrWhiteSpace())
            {
                filenameBuilder.Append(fileNameSuffix);
            }

            filenameBuilder.Append(extension);

            var newFileName = Path.Combine(newFolder, filenameBuilder.ToString());
            var transferMode = TransferMode.Move;

            if (readOnly)
            {
                transferMode = _configService.CopyUsingHardlinks ? TransferMode.HardLinkOrCopy : TransferMode.Copy;
            }

            _diskTransferService.TransferFile(path, newFileName, transferMode, true);

            return new TExtraFile
            {
                ResearcherId = researcher.Id,
                WorkId = workFile.WorkVersion.Value.WorkId,
                WorkFileId = workFile.Id,
                RelativePath = researcher.Path.GetRelativePath(newFileName),
                Extension = extension
            };
        }

        protected TExtraFile MoveFile(Researcher researcher, WorkFile workFile, TExtraFile extraFile, string fileNameSuffix = null)
        {
            _logger.Trace("Renaming extra file: {0}", extraFile);

            var newFolder = Path.GetDirectoryName(workFile.Path);
            var filenameBuilder = new StringBuilder(Path.GetFileNameWithoutExtension(workFile.Path));

            if (fileNameSuffix.IsNotNullOrWhiteSpace())
            {
                filenameBuilder.Append(fileNameSuffix);
            }

            filenameBuilder.Append(extraFile.Extension);

            var existingFileName = Path.Combine(researcher.Path, extraFile.RelativePath);
            var newFileName = Path.Combine(newFolder, filenameBuilder.ToString());

            if (newFileName.PathNotEquals(existingFileName))
            {
                try
                {
                    _logger.Trace("Renaming extra file: {0} to {1}", extraFile, newFileName);

                    _diskProvider.MoveFile(existingFileName, newFileName);
                    extraFile.RelativePath = researcher.Path.GetRelativePath(newFileName);

                    _logger.Trace("Renamed extra file from: {0}", extraFile);

                    return extraFile;
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to move file after rename: {0}", existingFileName);
                }
            }

            return null;
        }
    }
}
