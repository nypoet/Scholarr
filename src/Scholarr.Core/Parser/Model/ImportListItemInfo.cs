using System;
using Scholarr.Core.Books;

namespace Scholarr.Core.Parser.Model
{
    public class ImportListItemInfo
    {
        public int ImportListId { get; set; }
        public string ImportList { get; set; }
        public string Researcher { get; set; }
        public string ResearcherForeignId { get; set; }
        public string Work { get; set; }
        public string WorkForeignId { get; set; }
        public string WorkVersionForeignId { get; set; }
        public DateTime ReleaseDate { get; set; }

        // Which works of a newly added researcher to bring in (#102)
        public ListWorksTypes ListWorks { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}] {1} [{2}]", ReleaseDate, Researcher, Work);
        }
    }
}
