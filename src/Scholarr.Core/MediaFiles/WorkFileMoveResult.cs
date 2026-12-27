using System.Collections.Generic;

namespace Scholarr.Core.MediaFiles
{
    public class WorkFileMoveResult
    {
        public WorkFileMoveResult()
        {
            OldFiles = new List<WorkFile>();
        }

        public WorkFile WorkFile { get; set; }
        public List<WorkFile> OldFiles { get; set; }
    }
}
