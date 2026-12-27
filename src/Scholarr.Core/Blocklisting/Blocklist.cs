using System;
using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.Datastore;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Blocklisting
{
    public class Blocklist : ModelBase
    {
        public int ResearcherId { get; set; }
        public Researcher Researcher { get; set; }
        public List<int> WorkIds { get; set; }
        public string SourceTitle { get; set; }
        public QualityModel Quality { get; set; }
        public DateTime Date { get; set; }
        public DateTime? PublishedDate { get; set; }
        public long? Size { get; set; }
        public DownloadProtocol Protocol { get; set; }
        public string Indexer { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public string Message { get; set; }
        public string TorrentInfoHash { get; set; }
    }
}
