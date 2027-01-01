using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Citations;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Notifications.Paperless
{
    public enum PaperlessResult
    {
        Sent,

        // As a new version of the document with the paper's earlier PDF
        Updated,
        AlreadyThere
    }

    public interface IPaperlessService
    {
        PaperlessResult Send(PaperlessSettings settings, int notificationId, Work work, WorkFile file);

        // Asks what became of the files that Paperless hadn't read yet
        void CheckTasks(PaperlessSettings settings, int notificationId);
    }

    // Adds PDFs to Paperless-ngx (#160). Never deletes anything there, and changes a document only by
    // adding a better PDF as a new version (#161).
    public class PaperlessService : IPaperlessService
    {
        public const string DocumentType = "Paper";
        public const string DoiField = "DOI";

        // The longest that Paperless takes
        private const int MaxName = 128;
        private const int MaxTitle = 127;
        private const int MaxLabel = 63;

        private static readonly object SendLock = new ();

        private readonly IPaperlessProxy _proxy;
        private readonly IPaperlessDocumentRepository _documents;
        private readonly ICitationExportService _citationExportService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public PaperlessService(IPaperlessProxy proxy, IPaperlessDocumentRepository documents, ICitationExportService citationExportService, IMediaFileService mediaFileService, IDiskProvider diskProvider, Logger logger)
        {
            _proxy = proxy;
            _documents = documents;
            _citationExportService = citationExportService;
            _mediaFileService = mediaFileService;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public static bool IsPdf(WorkFile file)
        {
            return Path.GetExtension(file.Path).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        }

        public PaperlessResult Send(PaperlessSettings settings, int notificationId, Work work, WorkFile file)
        {
            // One at a time, or the same PDF or journal could be added twice
            lock (SendLock)
            {
                var sent = _documents.FindByWork(notificationId, work.Id).Where(d => d.Server == Server(settings)).ToList();
                var document = sent.FirstOrDefault(d => d.WorkFileId == file.Id);

                if (document != null && IsThere(settings, document))
                {
                    return PaperlessResult.AlreadyThere;
                }

                if (document == null)
                {
                    var files = _mediaFileService.GetFilesByWork(work.Id).Select(f => f.Id).ToHashSet();

                    // One that Scholarr has replaced since, also when Paperless was off at the time. With
                    // more than one there is no telling which of them this file replaces.
                    var replaced = sent.Where(d => !files.Contains(d.WorkFileId)).ToList();
                    document = replaced.Count == 1 ? replaced[0] : null;

                    if (document != null && IsThere(settings, document))
                    {
                        return SendVersion(settings, document, work, file);
                    }
                }

                document ??= new PaperlessDocument { NotificationId = notificationId, Server = Server(settings), WorkId = work.Id };

                var content = Read(file);

                // Paperless 3 uses SHA-256, older ones MD5
                document.DocumentId = _proxy.FindByChecksum(settings, Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant(), Convert.ToHexString(MD5.HashData(content)).ToLowerInvariant());
                document.TaskId = document.DocumentId == null ? _proxy.Upload(settings, Upload(settings, work, file, content)) : null;
                document.WorkFileId = file.Id;
                _documents.Upsert(document);

                return document.DocumentId == null ? PaperlessResult.Sent : PaperlessResult.AlreadyThere;
            }
        }

        private PaperlessResult SendVersion(PaperlessSettings settings, PaperlessDocument document, Work work, WorkFile file)
        {
            if (document.TaskId != null)
            {
                throw new PaperlessException("Paperless-ngx is still reading the earlier PDF. Try again later");
            }

            if (!_proxy.HasVersions(settings))
            {
                _logger.Info("{0} has a better PDF now, but Paperless-ngx keeps the earlier one. Version 3.0 or newer can have both", work.Title);

                return PaperlessResult.AlreadyThere;
            }

            document.TaskId = _proxy.UploadVersion(settings, document.DocumentId.Value, Path.GetFileName(file.Path), Read(file), Shorten(file.Quality?.Quality?.Name ?? "PDF", MaxLabel));
            document.WorkFileId = file.Id;
            _documents.Update(document);

            return PaperlessResult.Updated;
        }

        public void CheckTasks(PaperlessSettings settings, int notificationId)
        {
            lock (SendLock)
            {
                foreach (var document in _documents.FindByNotification(notificationId).Where(d => d.TaskId != null && d.Server == Server(settings)))
                {
                    CheckTask(settings, document);
                }
            }
        }

        private byte[] Read(WorkFile file)
        {
            using var stream = _diskProvider.OpenReadStream(file.Path);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);

            return memory.ToArray();
        }

        private bool IsThere(PaperlessSettings settings, PaperlessDocument document)
        {
            if (document.TaskId != null && !CheckTask(settings, document))
            {
                // Still being read
                return true;
            }

            // The user may have deleted it
            return document.DocumentId != null && _proxy.Exists(settings, document.DocumentId.Value);
        }

        // Whether Paperless is done with it
        private bool CheckTask(PaperlessSettings settings, PaperlessDocument document)
        {
            var task = _proxy.GetTask(settings, document.TaskId);

            if (task?.IsDone == false)
            {
                return false;
            }

            if (task != null && task.DocumentId == null)
            {
                _logger.Warn("Paperless-ngx couldn't add the PDF of work {0}: {1}", document.WorkId, task.Message);
            }

            if (document.DocumentId == null)
            {
                document.DocumentId = task?.DocumentId;
            }
            else if (task?.DocumentId == null)
            {
                // A new version that failed, or nobody knows; the document still has the earlier PDF, so this one can be sent again
                document.WorkFileId = 0;
            }

            document.TaskId = null;
            _documents.Update(document);

            return true;
        }

        private PaperlessUpload Upload(PaperlessSettings settings, Work work, WorkFile file, byte[] content)
        {
            var paper = _citationExportService.ExportByWork(new List<int> { work.Id }).GetValueOrDefault(work.Id) ?? new CslItem { Title = work.Title };
            var correspondent = Correspondent(settings, paper, work);

            var upload = new PaperlessUpload
            {
                FileName = Path.GetFileName(file.Path),
                Content = content,
                Title = Shorten(paper.Title ?? work.Title, MaxTitle),
                Date = work.ReleaseDate,
                Correspondent = correspondent.IsNullOrWhiteSpace() ? null : _proxy.FindOrAdd(settings, "correspondents", Shorten(correspondent, MaxName)),
                DocumentType = _proxy.FindOrAdd(settings, "document_types", DocumentType),
                Tag = settings.DocumentTag.IsNullOrWhiteSpace() ? null : _proxy.FindOrAdd(settings, "tags", Shorten(settings.DocumentTag, MaxName))
            };

            if (paper.Doi.IsNotNullOrWhiteSpace())
            {
                var (id, type) = _proxy.FindOrAddField(settings, DoiField);

                // The user may have made this field already, as text
                if (type == "url")
                {
                    upload.Fields[id] = "https://doi.org/" + paper.Doi;
                }
                else if (type is "string" or "longtext" && paper.Doi.Length <= MaxName)
                {
                    upload.Fields[id] = paper.Doi;
                }
            }

            return upload;
        }

        private static string Correspondent(PaperlessSettings settings, CslItem paper, Work work)
        {
            var first = paper.Author?.FirstOrDefault();

            return (PaperlessFiledUnder)settings.FiledUnder switch
            {
                PaperlessFiledUnder.Journal => paper.ContainerTitle,
                PaperlessFiledUnder.FirstAuthor => first == null ? null : first.Literal ?? $"{first.Given} {first.Family}",
                PaperlessFiledUnder.Researcher => work.ResearcherMetadata?.Value?.Name,
                _ => null
            };
        }

        // Without cutting a letter such as an emoji in half
        private static string Shorten(string text, int length)
        {
            text = text.Trim();

            if (text.Length <= length)
            {
                return text;
            }

            var starts = StringInfo.ParseCombiningCharacters(text);

            return text[..starts.Last(s => s < length)].TrimEnd() + "…";
        }

        private static string Server(PaperlessSettings settings)
        {
            return settings.BaseUrl.TrimEnd('/').ToLowerInvariant();
        }
    }
}
