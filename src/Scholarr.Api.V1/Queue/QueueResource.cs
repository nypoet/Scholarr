using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Api.V1.Author;
using Scholarr.Api.V1.Books;
using Scholarr.Api.V1.CustomFormats;
using Scholarr.Common.Extensions;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.Indexers;
using Scholarr.Core.Qualities;
using Scholarr.Http.REST;

namespace Scholarr.Api.V1.Queue
{
    public class QueueResource : RestResource
    {
        public int? AuthorId { get; set; }
        public int? BookId { get; set; }
        public AuthorResource Author { get; set; }
        public BookResource Book { get; set; }
        public QualityModel Quality { get; set; }
        public List<CustomFormatResource> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public decimal Size { get; set; }
        public string Title { get; set; }
        public decimal Sizeleft { get; set; }
        public TimeSpan? Timeleft { get; set; }
        public DateTime? EstimatedCompletionTime { get; set; }
        public string Status { get; set; }
        public TrackedDownloadStatus? TrackedDownloadStatus { get; set; }
        public TrackedDownloadState? TrackedDownloadState { get; set; }
        public List<TrackedDownloadStatusMessage> StatusMessages { get; set; }
        public string ErrorMessage { get; set; }
        public string DownloadId { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string DownloadClient { get; set; }
        public bool DownloadClientHasPostImportCategory { get; set; }
        public string Indexer { get; set; }
        public string OutputPath { get; set; }
        public bool DownloadForced { get; set; }
    }

    public static class QueueResourceMapper
    {
        public static QueueResource ToResource(this Scholarr.Core.Queue.Queue model, bool includeResearcher, bool includeWork)
        {
            if (model == null)
            {
                return null;
            }

            var customFormats = model.RemoteWork?.CustomFormats;
            var customFormatScore = model.RemoteWork?.Researcher?.QualityProfile?.Value?.CalculateCustomFormatScore(customFormats) ?? 0;

            return new QueueResource
            {
                Id = model.Id,
                AuthorId = model.Researcher?.Id,
                BookId = model.Work?.Id,
                Author = includeResearcher && model.Researcher != null ? model.Researcher.ToResource() : null,
                Book = includeWork && model.Work != null ? model.Work.ToResource() : null,
                Quality = model.Quality,
                CustomFormats = customFormats?.ToResource(false),
                CustomFormatScore = customFormatScore,
                Size = model.Size,
                Title = model.Title,
                Sizeleft = model.Sizeleft,
                Timeleft = model.Timeleft,
                EstimatedCompletionTime = model.EstimatedCompletionTime,
                Status = model.Status.FirstCharToLower(),
                TrackedDownloadStatus = model.TrackedDownloadStatus,
                TrackedDownloadState = model.TrackedDownloadState,
                StatusMessages = model.StatusMessages,
                ErrorMessage = model.ErrorMessage,
                DownloadId = model.DownloadId,
                Protocol = model.Protocol,
                DownloadClient = model.DownloadClient,
                DownloadClientHasPostImportCategory = model.DownloadClientHasPostImportCategory,
                Indexer = model.Indexer,
                OutputPath = model.OutputPath,
                DownloadForced = model.DownloadForced
            };
        }

        public static List<QueueResource> ToResource(this IEnumerable<Scholarr.Core.Queue.Queue> models, bool includeResearcher, bool includeWork)
        {
            return models.Select((m) => ToResource(m, includeResearcher, includeWork)).ToList();
        }
    }
}
