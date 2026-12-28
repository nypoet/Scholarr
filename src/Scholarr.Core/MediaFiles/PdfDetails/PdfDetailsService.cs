using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    public interface IPdfDetailsService
    {
        // The details it wrote, or null when it left the file alone. Never throws: the paper itself
        // matters more than what the PDF says about it.
        PaperDetails WriteOnImport(WorkFile workFile, Researcher researcher, Work work);

        // The PDFs of these works that would change, or that would be left alone
        List<PdfDetailsPreview> Preview(List<int> workIds, bool fillGapsOnly);
    }

    public class PdfDetailsService : IPdfDetailsService, IExecute<WritePdfDetailsCommand>
    {
        private readonly IConfigService _configService;
        private readonly ICitationExportService _citationExportService;
        private readonly IDiskProvider _diskProvider;
        private readonly IRootFolderWatchingService _rootFolderWatchingService;
        private readonly IUpdateWorkFileService _updateWorkFileService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public PdfDetailsService(IConfigService configService,
                                 ICitationExportService citationExportService,
                                 IDiskProvider diskProvider,
                                 IRootFolderWatchingService rootFolderWatchingService,
                                 IUpdateWorkFileService updateWorkFileService,
                                 IMediaFileService mediaFileService,
                                 IEventAggregator eventAggregator,
                                 Logger logger)
        {
            _configService = configService;
            _citationExportService = citationExportService;
            _diskProvider = diskProvider;
            _rootFolderWatchingService = rootFolderWatchingService;
            _updateWorkFileService = updateWorkFileService;
            _mediaFileService = mediaFileService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public PaperDetails WriteOnImport(WorkFile workFile, Researcher researcher, Work work)
        {
            if (_configService.WritePdfDetails == WritePdfDetails.Never || !IsPdf(workFile))
            {
                return null;
            }

            return Write(workFile, researcher, work, _configService.ExistingPdfDetails == ExistingPdfDetails.FillGaps);
        }

        public List<PdfDetailsPreview> Preview(List<int> workIds, bool fillGapsOnly)
        {
            return workIds.Distinct().SelectMany(id => _mediaFileService.GetFilesByWork(id).Where(IsPdf).Select(f => Preview(f, id, fillGapsOnly))).Where(p => p != null).ToList();
        }

        public void Execute(WritePdfDetailsCommand message)
        {
            var files = _mediaFileService.Get(message.Files).Where(IsPdf).ToList();
            var written = 0;

            foreach (var file in files)
            {
                _logger.ProgressInfo("Writing details into PDF {0} of {1}", files.IndexOf(file) + 1, files.Count);

                // The file can have been unlinked since the preview
                var work = file.WorkVersion?.Value?.Work?.Value;

                if (work == null)
                {
                    continue;
                }

                var details = Write(file, file.Researcher.Value, work, message.FillGapsOnly);

                if (details != null)
                {
                    _mediaFileService.Update(file);
                    _eventAggregator.PublishEvent(new PdfDetailsWrittenEvent(file, details));
                    written++;
                }
            }

            _logger.ProgressInfo("Wrote details into {0} of {1} PDFs", written, files.Count);
        }

        // Null when the file has everything already
        private PdfDetailsPreview Preview(WorkFile workFile, int workId, bool fillGapsOnly)
        {
            var preview = new PdfDetailsPreview { WorkId = workId, WorkFileId = workFile.Id, Path = workFile.Path };

            try
            {
                var file = ReadFile(workFile.Path);
                var result = PdfDetailsWriter.Write(file, Details(workId), fillGapsOnly);

                if (result.AsSpan().SequenceEqual(file))
                {
                    return null;
                }

                var before = PdfDetailsWriter.Read(file);

                preview.Changes = PdfDetailsWriter.Read(result)
                    .Where(v => v.Value != before[v.Key])
                    .Select(v => new PdfDetailChange { Field = v.Key, OldValue = before[v.Key], NewValue = v.Value })
                    .ToList();
            }
            catch (PdfDetailsException e)
            {
                preview.Skipped = e.Message;
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't read {0}", workFile.Path);
                preview.Skipped = "it can't be read";
            }

            return preview;
        }

        private static bool IsPdf(WorkFile workFile)
        {
            return Path.GetExtension(workFile.Path).EqualsIgnoreCase(".pdf");
        }

        private PaperDetails Details(int workId)
        {
            return PaperDetails.From(_citationExportService.Export(new List<int> { workId }).Single());
        }

        private byte[] ReadFile(string path)
        {
            using var stream = _diskProvider.OpenReadStream(path);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);

            return memory.ToArray();
        }

        private PaperDetails Write(WorkFile workFile, Researcher researcher, Work work, bool fillGapsOnly)
        {
            var copy = workFile.Path + ".partial~";

            try
            {
                var details = Details(work.Id);
                var file = ReadFile(workFile.Path);
                var result = PdfDetailsWriter.Write(file, details, fillGapsOnly);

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
