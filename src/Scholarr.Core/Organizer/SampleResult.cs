using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;

namespace Scholarr.Core.Organizer
{
    public class SampleResult
    {
        public string FileName { get; set; }
        public Researcher Researcher { get; set; }
        public Work Work { get; set; }
        public WorkFile WorkFile { get; set; }
    }
}
