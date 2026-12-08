using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Localization
{
    // Phase 2 (#42): the interface says Researcher, Work, Version and Collection, not Author, Book,
    // Edition and Series. Translation key names and code identifiers keep the old words; only text
    // users read is checked: English strings and labels written in frontend code.
    [TestFixture]
    public class ScholarlyTermsFixture : CoreTest
    {
        private static readonly Regex OldTerm = new (@"\b(authors?|books?|editions?|series)\b", RegexOptions.IgnoreCase);

        // A label, title, message or returned string literal, or a template literal in JSX, using an old term
        private static readonly Regex CodeLiteral = new (@"((label|title|message|placeholder|legend|helpText)\s*[:=]\s*|return\s+|\{)['""`][^'""`]*\b(Authors?|Books?|Editions?|Series)\b[^'""`]*['""`]");

        // A line of JSX text using an old term
        private static readonly Regex JsxText = new (@"^\s+[^<>{}=;()'""`/*:,.]*\b(Authors?|Books?|Editions?|Series)\b[^<>{}=;()'""`]*$");

        private static readonly Regex BlockComment = new (@"/\*.*?\*/", RegexOptions.Singleline);

        // Not converted yet: the work pages and activity (part 2) and settings and system (part 3).
        // Remove entries as they are converted; the list is empty when #42 closes.
        private static readonly HashSet<string> PendingStrings = new ()
        {
            "AddedAuthorSettings", "AllAuthorBooks", "AllowAuthorChangeClickToChangeAuthor", "AllowFingerprintingHelpText",
            "AnyEditionOkHelpText", "AuthorClickToChangeBook", "AuthorFolderFormat", "AuthorNameHelpText",
            "AutoUnmonitorPreviouslyDownloadedBooksHelpText", "AutomaticallySwitchEdition", "BookIndex", "BookIsDownloading",
            "BookIsDownloadingInterp", "BookNaming", "BookStudio", "BookTitle",
            "CalibreContentServerText", "CollapseMultipleBooks", "CollapseMultipleBooksHelpText", "CopyUsingHardlinksHelpText",
            "CreateEmptyAuthorFolders", "CreateEmptyAuthorFoldersHelpText", "CutoffFormatScoreHelpText", "CutoffHelpText",
            "DataListMonitorAll", "DataListMonitorNone", "DataListMonitorSpecificBook", "DefaultMetadataProfileIdHelpText",
            "DefaultMonitorOptionHelpText", "DefaultQualityProfileIdHelpText", "DefaultTagsHelpText", "DeleteBookFile",
            "DeleteEmptyFoldersHelpText", "DeleteSelectedBookFiles", "DeleteSelectedBookFilesMessageText", "DownloadClientTagHelpText",
            "EditBook", "Edition", "EditionsHelpText", "EmbedMetadataHelpText",
            "EmbedMetadataInBookFiles", "EnableAutomaticAddHelpText", "FilterAuthor", "FilterPlaceHolder",
            "ForeignIdHelpText", "GrabReleaseMessageText", "IfYouDontAddAnImportListExclusionAndTheAuthorHasAMetadataProfileOtherThanNoneThenThisBookMayBeReaddedDuringTheNextAuthorRefresh", "IgnoreDeletedBooks",
            "IgnoredMetaHelpText", "ImportExtraFilesHelpText", "IncludeUnknownAuthorItemsHelpText", "IndexerTagsHelpText",
            "IsInUseCantDeleteAMetadataProfileThatIsAttachedToAnAuthorOrImportList", "IsInUseCantDeleteAQualityProfileThatIsAttachedToAnAuthorOrImportList", "LoadingEditionsFailed", "ManualImportSelectEdition",
            "MassBookSearch", "MassBookSearchWarning", "MetadataSettingsSummary", "MinPagesHelpText",
            "MissingFromDisk", "MonitorExistingBooks", "MonitorNewBooks", "MountCheckMessage",
            "MusicBrainzAuthorID", "MusicBrainzBookID", "NoTagsHaveBeenAddedYet", "NotificationsSettingsUpdateMapPathsFromHelpText",
            "NotificationsSettingsUpdateMapPathsToHelpText", "OnAuthorAdded", "OnAuthorAddedHelpText", "OnAuthorDelete",
            "OnAuthorDeleteHelpText", "OnBookDelete", "OnBookDeleteHelpText", "OnBookFileDelete",
            "OnBookFileDeleteForUpgrade", "OnBookFileDeleteForUpgradeHelpText", "OnBookFileDeleteHelpText", "OnBookRetagHelpText",
            "OnBookTagUpdate", "PathHelpText", "ReadarrSupportsMultipleListsForImportingBooksAndAuthorsIntoTheDatabase", "RecycleBinHelpText",
            "RefreshBook", "RemotePathMappingCheckDownloadPermissions", "RemotePathMappingCheckImportFailed", "RenameBooks",
            "RescanAfterRefreshHelpText", "RescanAuthorFolderAfterRefresh", "SearchBook", "SearchForAllCutoffUnmetBooks",
            "SearchForAllMissingBooks", "SelectBook", "SelectEdition", "SelectedCountBooksSelectedInterp",
            "Series", "SeriesNumber", "ShouldMonitorExisting", "ShouldMonitorExistingHelpText",
            "ShouldMonitorHelpText", "ShowBookTitleHelpText", "ShowUnknownAuthorItems", "SkipBooksWithMissingReleaseDate",
            "SkipBooksWithNoISBNOrASIN", "SkipFreeSpaceCheckWhenImportingHelpText", "SkipPartBooksAndSets", "SkipSecondarySeriesBooks",
            "SkipWorkTypesHelpText", "SorryThatBookCannotBeFound", "SpecificBook", "StandardBookFormat",
            "TagsHelpText", "TagsSettingsSummary", "TheBooksFilesWillBeDeleted", "TotalBookCountBooksTotalBookFileCountBooksWithFilesInterp",
            "UnmonitoredHelpText", "UpdateCoversHelpText",
        };

        private static readonly HashSet<string> PendingFiles = new ()
        {
            "Activity/History/Details/HistoryDetailsModal.js", "Activity/History/HistoryEventTypeCell.js",
            "Book/Editor/Delete/DeleteBookModalContent.js", "Book/Index/Menus/BookIndexSortMenu.js",
            "Bookshelf/Bookshelf.js", "Bookshelf/BookshelfFooter.js",
            "InteractiveImport/Author/SelectAuthorModalContent.js", "InteractiveImport/Book/SelectBookModalContent.js",
            "InteractiveImport/Edition/SelectEditionModalContent.js", "InteractiveImport/Interactive/InteractiveImportModalContent.js",
            "Settings/MediaManagement/Naming/Naming.js", "Store/Actions/blocklistActions.js",
            "Store/Actions/bookActions.js", "Store/Actions/bookIndexActions.js",
            "Store/Actions/historyActions.js", "Store/Actions/seriesActions.js",
            "Store/Actions/wantedActions.js",
        };

        private static string RepositoryRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "frontend", "src")))
            {
                dir = dir.Parent;
            }

            if (dir == null)
            {
                Assert.Ignore("frontend/src not found next to the test binaries");
            }

            return dir.FullName;
        }

        private static Dictionary<string, string> EnglishStrings()
        {
            var file = Path.Combine(RepositoryRoot(), "src", "NzbDrone.Core", "Localization", "Core", "en.json");

            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file));
        }

        [Test]
        public void english_strings_should_use_scholarly_terms()
        {
            EnglishStrings()
                .Where(s => !PendingStrings.Contains(s.Key) && OldTerm.IsMatch(s.Value))
                .Select(s => $"{s.Key}: {s.Value}")
                .Should().BeEmpty();
        }

        [Test]
        public void frontend_labels_should_use_scholarly_terms()
        {
            var src = Path.Combine(RepositoryRoot(), "frontend", "src");

            Directory.EnumerateFiles(src, "*.*", SearchOption.AllDirectories)
                .Where(f => Regex.IsMatch(f, @"\.(js|tsx?)$"))
                .Select(f => (file: Path.GetRelativePath(src, f).Replace('\\', '/'), text: BlockComment.Replace(File.ReadAllText(f), string.Empty)))
                .Where(f => !PendingFiles.Contains(f.file))
                .SelectMany(f => f.text.Split('\n')
                    .Select((line, i) => (f.file, line, i))
                    .Where(x => !x.line.TrimStart().StartsWith("//") && (CodeLiteral.IsMatch(x.line) || JsxText.IsMatch(x.line))))
                .Select(x => $"{x.file}:{x.i + 1}: {x.line.Trim()}")
                .Should().BeEmpty();
        }

        // The pending lists must not hide converted text: every entry still needs converting
        [Test]
        public void pending_lists_should_only_name_unconverted_text()
        {
            var strings = EnglishStrings();

            PendingStrings.Where(k => !strings.TryGetValue(k, out var v) || !OldTerm.IsMatch(v)).Should().BeEmpty();
        }

        [TestCase("Add New Author", true)]
        [TestCase("Missing books", true)]
        [TestCase("Series (3)", true)]
        [TestCase("Add New Researcher", false)]
        [TestCase("Ebook format", false)]
        [TestCase("Bookmarks", false)]
        public void old_term_pattern_should_match_whole_words(string text, bool expected)
        {
            OldTerm.IsMatch(text).Should().Be(expected);
        }
    }
}
