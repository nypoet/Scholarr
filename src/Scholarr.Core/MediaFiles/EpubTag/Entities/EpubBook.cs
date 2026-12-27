using System.Collections.Generic;

namespace VersOne.Epub
{
    public class EpubBook
    {
        public string FilePath { get; set; }
        public string Title { get; set; }
        public string Researcher { get; set; }
        public List<string> ResearcherList { get; set; }
        public EpubSchema Schema { get; set; }
    }
}
