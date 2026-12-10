namespace NzbDrone.Core.Parser.Model
{
    // A release from the Open Access indexer (#64): one open copy of a work, with a direct PDF
    // link. It names its work by ID, so it is never matched by title; the copy is found again
    // from the link, which also works after the release was held as pending.
    public class DirectReleaseInfo : ReleaseInfo
    {
        public string ForeignBookId { get; set; }

        public ParsedBookInfo ToParsedBookInfo()
        {
            return new ParsedBookInfo
            {
                AuthorName = Author,
                BookTitle = Book,
                ForeignBookId = ForeignBookId,
                ReleaseTitle = Title,
                ReleaseDate = PublishDate.Year.ToString(),
                Quality = QualityParser.ParseQuality(Title)
            };
        }
    }
}
