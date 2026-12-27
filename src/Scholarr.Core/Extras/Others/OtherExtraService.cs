using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Extras.Files;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Extras.Others
{
    public class OtherExtraService : ExtraFileManager<OtherExtraFile>
    {
        private readonly IOtherExtraFileService _otherExtraFileService;
        private readonly IMediaFileAttributeService _mediaFileAttributeService;

        public OtherExtraService(IConfigService configService,
                                 IDiskProvider diskProvider,
                                 IDiskTransferService diskTransferService,
                                 IOtherExtraFileService otherExtraFileService,
                                 IMediaFileAttributeService mediaFileAttributeService,
                                 Logger logger)
            : base(configService, diskProvider, diskTransferService, logger)
        {
            _otherExtraFileService = otherExtraFileService;
            _mediaFileAttributeService = mediaFileAttributeService;
        }

        public override int Order => 2;

        public override IEnumerable<ExtraFile> CreateAfterResearcherScan(Researcher researcher, List<WorkFile> workFiles)
        {
            return Enumerable.Empty<ExtraFile>();
        }

        public override IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, WorkFile workFile)
        {
            return Enumerable.Empty<ExtraFile>();
        }

        public override IEnumerable<ExtraFile> CreateAfterWorkImport(Researcher researcher, Work work, string researcherFolder, string workFolder)
        {
            return Enumerable.Empty<ExtraFile>();
        }

        public override IEnumerable<ExtraFile> MoveFilesAfterRename(Researcher researcher, List<WorkFile> workFiles)
        {
            var extraFiles = _otherExtraFileService.GetFilesByResearcher(researcher.Id);
            var movedFiles = new List<OtherExtraFile>();

            foreach (var workFile in workFiles)
            {
                var extraFilesForTrackFile = extraFiles.Where(m => m.BookFileId == workFile.Id).ToList();

                foreach (var extraFile in extraFilesForTrackFile)
                {
                    movedFiles.AddIfNotNull(MoveFile(researcher, workFile, extraFile));
                }
            }

            _otherExtraFileService.Upsert(movedFiles);

            return movedFiles;
        }

        public override ExtraFile Import(Researcher researcher, WorkFile workFile, string path, string extension, bool readOnly)
        {
            var extraFile = ImportFile(researcher, workFile, path, readOnly, extension, null);

            _mediaFileAttributeService.SetFilePermissions(path);
            _otherExtraFileService.Upsert(extraFile);

            return extraFile;
        }
    }
}
