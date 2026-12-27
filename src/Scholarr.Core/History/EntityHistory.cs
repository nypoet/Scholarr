using System;
using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.History
{
    public class EntityHistory : ModelBase
    {
        public const string DOWNLOAD_CLIENT = "downloadClient";
        public const string RELEASE_SOURCE = "releaseSource";
        public const string RELEASE_GROUP = "releaseGroup";
        public const string SIZE = "size";
        public const string INDEXER = "indexer";

        public EntityHistory()
        {
            Data = new Dictionary<string, string>();
        }

        public int WorkId { get; set; }
        public int ResearcherId { get; set; }
        public string SourceTitle { get; set; }
        public QualityModel Quality { get; set; }
        public DateTime Date { get; set; }
        public Work Work { get; set; }
        public Researcher Researcher { get; set; }
        public EntityHistoryEventType EventType { get; set; }
        public Dictionary<string, string> Data { get; set; }

        public string DownloadId { get; set; }
    }

    public enum EntityHistoryEventType
    {
        Unknown = 0,
        Grabbed = 1,
        BookFileImported = 3,
        DownloadFailed = 4,
        BookFileDeleted = 5,
        BookFileRenamed = 6,
        BookImportIncomplete = 7,
        DownloadImported = 8,
        DownloadIgnored = 10
    }
}
