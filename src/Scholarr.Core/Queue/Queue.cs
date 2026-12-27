using System;
using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Download.TrackedDownloads;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Queue
{
    public class Queue : ModelBase
    {
        public Researcher Researcher { get; set; }
        public Work Work { get; set; }
        public QualityModel Quality { get; set; }
        public decimal Size { get; set; }
        public string Title { get; set; }
        public decimal Sizeleft { get; set; }
        public TimeSpan? Timeleft { get; set; }
        public DateTime? EstimatedCompletionTime { get; set; }
        public string Status { get; set; }
        public TrackedDownloadStatus? TrackedDownloadStatus { get; set; }
        public TrackedDownloadState? TrackedDownloadState { get; set; }
        public List<TrackedDownloadStatusMessage> StatusMessages { get; set; }
        public string DownloadId { get; set; }
        public RemoteWork RemoteWork { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string DownloadClient { get; set; }
        public bool DownloadClientHasPostImportCategory { get; set; }
        public string Indexer { get; set; }
        public string OutputPath { get; set; }
        public string ErrorMessage { get; set; }
        public bool DownloadForced { get; set; }
    }
}
