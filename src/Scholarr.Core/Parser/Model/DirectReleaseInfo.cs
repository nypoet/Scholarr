namespace Scholarr.Core.Parser.Model
{
    // A release from the Open Access indexer (#64): one open copy of a work, with a direct PDF
    // link. It names its work by ID, so it is never matched by title; the copy is found again
    // from the link, which also works after the release was held as pending.
    public class DirectReleaseInfo : ReleaseInfo
    {
        public string ForeignWorkId { get; set; }

        public ParsedWorkInfo ToParsedWorkInfo()
        {
            return new ParsedWorkInfo
            {
                ResearcherName = Researcher,
                WorkTitle = Work,
                ForeignWorkId = ForeignWorkId,
                ReleaseTitle = Title,
                ReleaseDate = PublishDate.Year.ToString(),
                Quality = QualityParser.ParseQuality(Title)
            };
        }
    }
}
