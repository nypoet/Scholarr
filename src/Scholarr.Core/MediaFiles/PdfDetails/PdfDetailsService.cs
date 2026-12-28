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
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles.Commands;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource.Merge;

namespace Scholarr.Core.MediaFiles.PdfDetails
{
    public interface IPdfDetailsService
    {
        // The details it wrote, or null when it left the file alone. Never throws: the paper itself
        // matters more than what the PDF says about it.
        PaperDetails WriteOnImport(WorkFile workFile, Researcher researcher, Work work);

        // The PDFs of these works that would change, or that would be left alone
        List<PdfDetailsPreview> Preview(List<int> workIds, bool fillGapsOnly);

        // The same for taking Scholarr's details out again
        List<PdfDetailsPreview> PreviewRemoval(List<int> workIds);
    }

    public class PdfDetailsService : IPdfDetailsService, IExecute<WritePdfDetailsCommand>, IExecute<RemovePdfDetailsCommand>, IExecute<UpdatePdfDetailsCommand>, IHandle<CommandExecutedEvent>
    {
        private readonly IConfigService _configService;
        private readonly ICitationExportService _citationExportService;
        private readonly IDiskProvider _diskProvider;
        private readonly IRootFolderWatchingService _rootFolderWatchingService;
        private readonly IUpdateWorkFileService _updateWorkFileService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public PdfDetailsService(IConfigService configService,
                                 ICitationExportService citationExportService,
                                 IDiskProvider diskProvider,
                                 IRootFolderWatchingService rootFolderWatchingService,
                                 IUpdateWorkFileService updateWorkFileService,
                                 IMediaFileService mediaFileService,
                                 IManageCommandQueue commandQueueManager,
                                 IEventAggregator eventAggregator,
                                 Logger logger)
        {
            _configService = configService;
            _citationExportService = citationExportService;
            _diskProvider = diskProvider;
            _rootFolderWatchingService = rootFolderWatchingService;
            _updateWorkFileService = updateWorkFileService;
            _mediaFileService = mediaFileService;
            _commandQueueManager = commandQueueManager;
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
            return Preview(workIds, (file, workId) => PdfDetailsWriter.Write(file, Details(workId), fillGapsOnly));
        }

        public List<PdfDetailsPreview> PreviewRemoval(List<int> workIds)
        {
            return Preview(workIds, (file, _) => WithoutDetails(file));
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

                if (WriteAndSave(file, work, message.FillGapsOnly))
                {
                    written++;
                }
            }

            _logger.ProgressInfo("Wrote details into {0} of {1} PDFs", written, files.Count);
        }

        public void Execute(RemovePdfDetailsCommand message)
        {
            var files = _mediaFileService.Get(message.Files).Where(IsPdf).ToList();
            var restored = 0;

            foreach (var file in files)
            {
                _logger.ProgressInfo("Taking details out of PDF {0} of {1}", files.IndexOf(file) + 1, files.Count);

                var work = file.WorkVersion?.Value?.Work?.Value;

                if (work != null && Change(file, file.Researcher.Value, work, WithoutDetails))
                {
                    _mediaFileService.Update(file);
                    _eventAggregator.PublishEvent(new PdfDetailsRemovedEvent(file));
                    restored++;
                }
            }

            _logger.ProgressInfo("Took details out of {0} of {1} PDFs", restored, files.Count);
        }

        public void Handle(CommandExecutedEvent message)
        {
            if (_configService.WritePdfDetails == WritePdfDetails.OnImportAndChange && ChangesDetails(message.Command.Body))
            {
                _commandQueueManager.Push(new UpdatePdfDetailsCommand(), CommandPriority.Low);
            }
        }

        // Only PDFs that Scholarr wrote into before, and each the way it was written then
        public void Execute(UpdatePdfDetailsCommand message)
        {
            foreach (var files in _mediaFileService.GetLinkedFiles().Where(IsPdf).Chunk(500))
            {
                var stamped = files.Select(f => (File: f, Stamp: ReadStamp(f.Path))).Where(f => f.Stamp != null).ToList();

                if (!stamped.Any())
                {
                    continue;
                }

                var details = _citationExportService.ExportByWork(stamped.Select(f => f.File.WorkVersion.Value.WorkId).Distinct().ToList());

                foreach (var (file, stamp) in stamped)
                {
                    var work = file.WorkVersion.Value.Work.Value;

                    if (details.TryGetValue(work.Id, out var item) && PdfDetailsWriter.Digest(PaperDetails.From(item)) != stamp.Value.Digest)
                    {
                        WriteAndSave(file, work, stamp.Value.FillGapsOnly);
                    }
                }
            }
        }

        private static bool ChangesDetails(Command command)
        {
            return command is RefreshResearcherCommand or BulkRefreshResearcherCommand or RefreshWorkCommand or BulkRefreshWorkCommand
                or FillInFromArxivCommand or MergePreprintsCommand or SplitWorkCommand;
        }

        // Just the end of the file, so that looking through a whole library stays quick
        private (string Digest, bool FillGapsOnly)? ReadStamp(string path)
        {
            try
            {
                if (!_diskProvider.FileExists(path))
                {
                    return null;
                }

                using var stream = _diskProvider.OpenReadStream(path);
                using var memory = new MemoryStream();
                stream.Seek(Math.Max(0, stream.Length - PdfDetailsWriter.TailLength), SeekOrigin.Begin);
                stream.CopyTo(memory);

                return PdfDetailsWriter.ReadStamp(memory.ToArray());
            }
            catch (Exception e)
            {
                _logger.Debug(e, "Couldn't read the end of {0}", path);
                return null;
            }
        }

        private bool WriteAndSave(WorkFile file, Work work, bool fillGapsOnly)
        {
            var details = Write(file, file.Researcher.Value, work, fillGapsOnly);

            if (details == null)
            {
                return false;
            }

            _mediaFileService.Update(file);
            _eventAggregator.PublishEvent(new PdfDetailsWrittenEvent(file, details));

            return true;
        }

        // The original, or the same bytes when Scholarr never wrote into the file
        private static byte[] WithoutDetails(byte[] file)
        {
            return PdfDetailsWriter.Original(file) ??
                (PdfDetailsWriter.HasDetails(file) ? throw new PdfDetailsException("another program has changed it since") : file);
        }

        private List<PdfDetailsPreview> Preview(List<int> workIds, Func<byte[], int, byte[]> change)
        {
            return workIds.Distinct().SelectMany(id => _mediaFileService.GetFilesByWork(id).Where(IsPdf).Select(f => Preview(f, id, change))).Where(p => p != null).ToList();
        }

        // Null when nothing would change
        private PdfDetailsPreview Preview(WorkFile workFile, int workId, Func<byte[], int, byte[]> change)
        {
            var preview = new PdfDetailsPreview { WorkId = workId, WorkFileId = workFile.Id, Path = workFile.Path };

            try
            {
                var file = ReadFile(workFile.Path);
                var result = change(file, workId);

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
            PaperDetails details = null;

            return Change(workFile, researcher, work, file => PdfDetailsWriter.Write(file, details = Details(work.Id), fillGapsOnly)) ? details : null;
        }

        // Puts the changed bytes in the file's place; false when nothing changed or it didn't work
        private bool Change(WorkFile workFile, Researcher researcher, Work work, Func<byte[], byte[]> change)
        {
            var copy = workFile.Path + ".partial~";

            try
            {
                var file = ReadFile(workFile.Path);
                var result = change(file);

                if (result.AsSpan().SequenceEqual(file))
                {
                    return false;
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

                _logger.Debug("Changed the details in {0}", workFile.Path);

                return true;
            }
            catch (PdfDetailsException e)
            {
                _logger.Info("Didn't change the details in {0}, because {1}", workFile.Path, e.Message);
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Couldn't change the details in {0}; the file is as it was", workFile.Path);
            }
            finally
            {
                RemoveCopy(copy);
            }

            return false;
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
