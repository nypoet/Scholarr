using System.Collections.Generic;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Metadata;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public class BasicLocalTrack
    {
        public string Path { get; set; }
        public ParsedTrackInfo FileTrackInfo { get; set; }
    }

    public class ResearcherTestCase
    {
        public string Researcher { get; set; }
        public MetadataProfile MetadataProfile { get; set; }
    }

    public class IdTestCase
    {
        public List<string> ExpectedMusicBrainzReleaseIds { get; set; }
        public List<ResearcherTestCase> LibraryResearchers { get; set; }
        public string Researcher { get; set; }
        public string Work { get; set; }
        public string Release { get; set; }
        public bool NewDownload { get; set; }
        public bool SingleRelease { get; set; }
        public List<BasicLocalTrack> Tracks { get; set; }
    }
}
