using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Organizer
{
    public class NamingConfig : ModelBase
    {
        public static NamingConfig Default => new NamingConfig
        {
            RenameBooks = true,
            ReplaceIllegalCharacters = true,
            ColonReplacementFormat = ColonReplacementFormat.Smart,
            StandardBookFormat = DefaultBookFormat,
            AuthorFolderFormat = DefaultAuthorFolderFormat,
        };

        // One file per work, directly in the researcher's folder (#44); renamed by default, as
        // downloaded papers have names like s10916-018-0982-x.pdf:
        // Thaier S. Hayajneh/Healthcare Blockchain System Using Smart Contracts (2018).pdf
        public const string DefaultBookFormat = "{Work ShortTitle} ({Work Year}){ (PartNumber)}";
        public const string DefaultAuthorFolderFormat = "{Researcher Name}";

        public bool RenameBooks { get; set; }
        public bool ReplaceIllegalCharacters { get; set; }
        public ColonReplacementFormat ColonReplacementFormat { get; set; }
        public string StandardBookFormat { get; set; }
        public string AuthorFolderFormat { get; set; }
    }
}
