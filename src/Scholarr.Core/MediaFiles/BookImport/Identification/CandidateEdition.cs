using System.Collections.Generic;
using Scholarr.Core.Books;

namespace Scholarr.Core.MediaFiles.BookImport.Identification
{
    public class CandidateEdition
    {
        public CandidateEdition()
        {
        }

        public CandidateEdition(Edition edition)
        {
            Edition = edition;
            ExistingFiles = new List<BookFile>();
        }

        public Edition Edition { get; set; }
        public List<BookFile> ExistingFiles { get; set; }
    }
}
