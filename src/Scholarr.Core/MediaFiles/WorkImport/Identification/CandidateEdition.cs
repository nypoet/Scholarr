using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.WorkImport.Identification
{
    public class CandidateEdition
    {
        public CandidateEdition()
        {
        }

        public CandidateEdition(Edition edition)
        {
            Edition = edition;
            ExistingFiles = new List<WorkFile>();
        }

        public Edition Edition { get; set; }
        public List<WorkFile> ExistingFiles { get; set; }
    }
}
