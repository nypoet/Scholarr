using System;
using System.Collections.Generic;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Parser.Model
{
    public class LocalWork
    {
        public string Path { get; set; }
        public int Part { get; set; }
        public int PartCount { get; set; }
        public long Size { get; set; }
        public DateTime Modified { get; set; }
        public ParsedTrackInfo FileTrackInfo { get; set; }
        public ParsedWorkInfo FolderTrackInfo { get; set; }
        public ParsedWorkInfo DownloadClientWorkInfo { get; set; }
        public List<string> AcoustIdResults { get; set; }
        public Researcher Researcher { get; set; }
        public Work Work { get; set; }
        public WorkVersion WorkVersion { get; set; }
        public Distance Distance { get; set; }
        public QualityModel Quality { get; set; }
        public IndexerFlags IndexerFlags { get; set; }
        public bool ExistingFile { get; set; }
        public bool AdditionalFile { get; set; }
        public bool SceneSource { get; set; }
        public string ReleaseGroup { get; set; }
        public string SceneName { get; set; }

        public override string ToString()
        {
            return Path;
        }
    }
}
