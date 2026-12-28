using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.Configuration;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    public interface IPdfDetailsService
    {
        // The details it wrote, or null when it left the file alone. Never throws: the paper itself
        // matters more than what the PDF says about it.
        PaperDetails WriteOnImport(WorkFile workFile, Researcher researcher, Work work);
    }

    public class PdfDetailsService : IPdfDetailsService
    {
        private readonly IConfigService _configService;
        private readonly ICitationExportService _citationExportService;
        private readonly IDiskProvider _diskProvider;
        private readonly IRootFolderWatchingService _rootFolderWatchingService;
        private readonly IUpdateWorkFileService _updateWorkFileService;
        private readonly Logger _logger;

        public PdfDetailsService(IConfigService configService,
                                 ICitationExportService citationExportService,
                                 IDiskProvider diskProvider,
                                 IRootFolderWatchingService rootFolderWatchingService,
                                 IUpdateWorkFileService updateWorkFileService,
                                 Logger logger)
        {
            _configService = configService;
            _citationExportService = citationExportService;
            _diskProvider = diskProvider;
            _rootFolderWatchingService = rootFolderWatchingService;
            _updateWorkFileService = updateWorkFileService;
            _logger = logger;
        }

        public PaperDetails WriteOnImport(WorkFile workFile, Researcher researcher, Work work)
        {
            if (_configService.WritePdfDetails == WritePdfDetails.Never || !Path.GetExtension(workFile.Path).EqualsIgnoreCase(".pdf"))
            {
                return null;
            }

            var copy = workFile.Path + ".partial~";

            try
            {
                var details = PaperDetails.From(_citationExportService.Export(new List<int> { work.Id }).Single());
                byte[] file;

                using (var stream = _diskProvider.OpenReadStream(workFile.Path))
                using (var memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    file = memory.ToArray();
                }

                var result = PdfDetailsWriter.Write(file, details, _configService.ExistingPdfDetails == ExistingPdfDetails.FillGaps);

                if (result.AsSpan().SequenceEqual(file))
                {
                    return null;
                }

                // A copy takes the file's place, so a download client that shares the file by hard link
                // keeps its own as it was. Copying first keeps the permissions.
                _diskProvider.CopyFile(workFile.Path, copy, true);

                using (var stream = _diskProvider.OpenWriteStream(copy))
                {
                    stream.Write(result);
                }

                _rootFolderWatchingService.ReportFileSystemChangeBeginning(workFile.Path);
                _diskProvider.MoveFile(copy, workFile.Path, true);
                _updateWorkFileService.ChangeFileDateForFile(workFile, researcher, work);

                workFile.Size = result.Length;
                workFile.Modified = _diskProvider.FileGetLastWrite(workFile.Path);

                _logger.Debug("Wrote the paper's details into {0}", workFile.Path);

                return details;
            }
            catch (PdfDetailsException e)
            {
                _logger.Info("Didn't write the paper's details into {0}, because {1}", workFile.Path, e.Message);
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't write the paper's details into {0}; the file is as it was", workFile.Path);
            }
            finally
            {
                RemoveCopy(copy);
            }

            return null;
        }

        private void RemoveCopy(string copy)
        {
            try
            {
                if (_diskProvider.FileExists(copy))
                {
                    _diskProvider.DeleteFile(copy);
                }
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't delete {0}", copy);
            }
        }
    }
}
