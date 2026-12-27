using Scholarr.Core.Parser;

namespace Scholarr.Core.IndexerSearch.Definitions
{
    public class WorkSearchCriteria : SearchCriteriaBase
    {
        public string WorkTitle { get; set; }
        public int WorkYear { get; set; }
        public string WorkIsbn { get; set; }
        public string Disambiguation { get; set; }

        public string WorkQuery => GetQueryTitle(WorkTitle.SplitWorkTitle(Author.Name).Item1);

        public override string ToString()
        {
            return $"[{Author.Name} - {WorkTitle}]";
        }
    }
}
