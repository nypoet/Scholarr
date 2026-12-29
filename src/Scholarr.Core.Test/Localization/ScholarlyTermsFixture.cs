using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using Scholarr.Core.Localization;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.Test.Framework;

namespace Scholarr.Core.Test.Localization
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

        // Strings that keep an old word on purpose, and why
        private static readonly Dictionary<string, string> AllowedStrings = new ()
        {
            { "ShowAllAuthors", "a paper's authors (#88), most of whom are not researchers in the library" },
            { "ShowAuthors", "a paper's authors on its poster (#122)" },
            { "ShowAuthorsHelpText", "a paper's authors on its poster (#122)" },
            { "SkipWorkTypesHelpText", "lists OpenAlex's work type names, which include book and book-chapter" },
            { "WorkAuthors", "a paper's authors (#88), next to the Researcher column" },
            { "WritePdfDetailsHelpText", "a paper's authors, in its PDF (#61)" },
            { "WorkTypeBook", "OpenAlex's work type 'book': a whole book, not Readarr's term for a work" },
            { "WorkTypeBookChapter", "OpenAlex's work type 'book-chapter'" }
        };

        // Readarr's words, and the music words it kept from Lidarr
        private static readonly Regex OldMessageTerm = new (@"\b(authors?|books?|editions?|series|e-?books?|audiobooks?|tracks?|albums?|artists?|discography|music)\b", RegexOptions.IgnoreCase);

        // A name from the code in a message, such as OnBookDelete
        private static readonly Regex OldCodeName = new (@"\b\w*(Author|Book|Edition|Album|Track)[A-Z]\w*");

        // String literals: verbatim, and ordinary or interpolated
        private static readonly Regex StringLiteral = new (@"(?:\$@|@\$|@)""(?<text>(?:""""|[^""])*)""|""(?<text>(?:\\.|[^""\\\n])*)""");

        // Texts in the code that keep an old word on purpose, and why
        private static readonly Dictionary<string, string> AllowedTexts = new ()
        {
            { "is not an author of this work", "a paper's authors" },
            { "is an author of {1} of the papers", "a paper's authors" },
            { "None of its authors is in the library", "a paper's authors" },
            { "OpenAlex lists no authors for work", "a paper's authors" },
            { "one of the authors belongs to", "a paper's authors" },
            { "The first author", "a paper's authors" },
            { "Couldn't read the title and author from", "the author a PDF names" },
            { "or author and book for programs made for Readarr", "says what the old names are" },
            { "Various Authors", "a name in files, not a message" },
            { "various authors", "a name in files, not a message" },
            { "Kindle Edition", "a name in files, not a message" },
            { "Drm Ebookbase Book Id(3)", "a name in files, not a message" },
            { "Misc books", "Newznab's name for a category" },
            { "updating all Music sections", "Plex's name for a kind of library" },
            { "At least one Music library is required", "Plex's name for a kind of library" },
            { "ability to track new downloads", "the verb" },
            { "potentially lose track of the download", "the verb" }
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
            var file = Path.Combine(RepositoryRoot(), "src", "Scholarr.Core", "Localization", "Core", "en.json");

            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file));
        }

        [Test]
        public void english_strings_should_use_scholarly_terms()
        {
            EnglishStrings()
                .Where(s => !AllowedStrings.ContainsKey(s.Key) && OldTerm.IsMatch(s.Value))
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
                .SelectMany(f => f.text.Split('\n')
                    .Select((line, i) => (f.file, line, i))
                    .Where(x => !x.line.TrimStart().StartsWith("//") && (CodeLiteral.IsMatch(x.line) || JsxText.IsMatch(x.line))))
                .Select(x => $"{x.file}:{x.i + 1}: {x.line.Trim()}")
                .Should().BeEmpty();
        }

        private static IEnumerable<(string file, string text)> TextsInCode()
        {
            var src = Path.Combine(RepositoryRoot(), "src");

            // Migrations describe old databases, and ApiNames holds the names of /api/v1
            return Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
                .Select(f => (path: f, file: Path.GetRelativePath(src, f).Replace('\\', '/')))
                .Where(f => !Regex.IsMatch(f.file, @"^[^/]*Test[^/]*/|/(Migration|ApiNames|obj|bin)/"))
                .SelectMany(f => File.ReadAllLines(f.path)
                    .Where(l => !l.TrimStart().StartsWith("//") && !l.Contains("Regex("))
                    .SelectMany(l => StringLiteral.Matches(l))
                    .Select(m => (f.file, m.Groups["text"].Value)));
        }

        // A text for people has more than one word; what is between braces is code
        private static bool HasOldTerm(string text)
        {
            var words = Regex.Replace(text, @"\{[^}]*\}", string.Empty).Trim();

            return words.Contains(' ') && (OldMessageTerm.IsMatch(words) || OldCodeName.IsMatch(words));
        }

        // Logs, reasons for refusing a release or file, errors, notifications and settings (#136)
        [Test]
        public void messages_should_use_scholarly_terms()
        {
            var texts = TextsInCode().ToList();

            texts.Should().Contain(t => t.text == "Work Grabbed");
            texts.Where(t => HasOldTerm(t.text) && !AllowedTexts.Keys.Any(t.text.Contains) && !t.text.Contains(@"\b"))
                .Select(t => $"{t.file}: {t.text}")
                .Should().BeEmpty();
        }

        // They follow "Work match is not close enough"
        [Test]
        public void reasons_for_a_poor_match_should_use_scholarly_terms()
        {
            var distance = new Distance();
            distance.AddString("researcher", "a", "b");
            distance.AddString("work", "a", "b");
            distance.AddBool("file_format", true);

            distance.Reasons.Should().Be("[researcher, work, file format]");
        }

        [Test]
        public void allowed_texts_should_still_be_in_the_code()
        {
            var texts = TextsInCode().Select(t => t.text).ToList();

            AllowedTexts.Keys.Where(k => !texts.Any(t => t.Contains(k))).Should().BeEmpty();
        }

        // Progress messages appear in the corner of the page while a task runs
        [Test]
        public void progress_messages_should_use_scholarly_terms()
        {
            var src = Path.Combine(RepositoryRoot(), "src", "Scholarr.Core");

            var messages = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\.Progress(?:Info|Debug|Trace)\(\$?""([^""]*)""")
                    .Select(m => $"{Path.GetFileName(f)}: {Regex.Replace(m.Groups[1].Value, @"\{[^}]*\}", string.Empty)}"))
                .ToList();

            messages.Should().NotBeEmpty();
            messages.Where(m => OldTerm.IsMatch(m.Split(": ", 2)[1])).Should().BeEmpty();
        }

        // An allowance must not hide text that no longer needs it
        [Test]
        public void allowed_strings_should_still_need_their_allowance()
        {
            var strings = EnglishStrings();

            AllowedStrings.Keys.Where(k => !strings.TryGetValue(k, out var v) || !OldTerm.IsMatch(v)).Should().BeEmpty();
        }

        [TestCase("Refresh Author", "Refresh Researcher")]
        [TestCase("Bulk Refresh Books", "Bulk Refresh Works")]
        [TestCase("Rename Edition", "Rename Version")]
        [TestCase("Refresh Series", "Refresh Collection")]
        [TestCase("Rss Sync", "Rss Sync")]
        [TestCase("Bookshelf Authority", "Bookshelf Authority")]
        public void task_names_should_use_scholarly_terms(string name, string expected)
        {
            ScholarlyTerms.ForDisplay(name).Should().Be(expected);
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
