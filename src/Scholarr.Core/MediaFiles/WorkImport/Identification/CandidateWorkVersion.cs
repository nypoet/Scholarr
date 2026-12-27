using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public class CandidateWorkVersion
    {
        public CandidateWorkVersion()
        {
        }

        public CandidateWorkVersion(WorkVersion workVersion)
        {
            WorkVersion = workVersion;
            ExistingFiles = new List<WorkFile>();
        }

        public WorkVersion WorkVersion { get; set; }
        public List<WorkFile> ExistingFiles { get; set; }
    }
}
