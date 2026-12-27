using Scholarr.Core.Datastore;

namespace Scholarr.Core.Organizer
{
    public class NamingConfig : ModelBase
    {
        public static NamingConfig Default => new NamingConfig
        {
            RenameWorks = true,
            ReplaceIllegalCharacters = true,
            ColonReplacementFormat = ColonReplacementFormat.Smart,
            StandardWorkFormat = DefaultWorkFormat,
            ResearcherFolderFormat = DefaultResearcherFolderFormat,
        };

        // One file per work, directly in the researcher's folder (#44); renamed by default, as
        // downloaded papers have names like s10916-018-0982-x.pdf:
        // Thaier S. Hayajneh/Healthcare Blockchain System Using Smart Contracts (2018).pdf
        public const string DefaultWorkFormat = "{Work ShortTitle} ({Work Year}){ (PartNumber)}";
        public const string DefaultResearcherFolderFormat = "{Researcher Name}";

        public bool RenameWorks { get; set; }
        public bool ReplaceIllegalCharacters { get; set; }
        public ColonReplacementFormat ColonReplacementFormat { get; set; }
        public string StandardWorkFormat { get; set; }
        public string ResearcherFolderFormat { get; set; }
    }
}
