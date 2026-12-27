using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Scholarr.Common.Cache;
using Scholarr.Common.EnsureThat;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Parser;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.Organizer
{
    public interface IBuildFileNames
    {
        string BuildWorkFileName(Researcher researcher, WorkVersion workVersion, WorkFile workFile, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null);
        string BuildWorkFilePath(Researcher researcher, WorkVersion workVersion, string fileName, string extension);
        string BuildWorkPath(Researcher researcher);
        BasicNamingConfig GetBasicNamingConfig(NamingConfig nameSpec);
        string GetResearcherFolder(Researcher researcher, NamingConfig namingConfig = null);
    }

    public class FileNameBuilder : IBuildFileNames
    {
        private readonly INamingConfigService _namingConfigService;
        private readonly IQualityDefinitionService _qualityDefinitionService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly ICached<WorkFormat[]> _trackFormatCache;
        private readonly Logger _logger;

        private static readonly Regex TitleRegex = new Regex(@"\{(?<prefix>[- ._\[(]*)(?<token>(?:[a-z0-9]+)(?:(?<separator>[- ._]+)(?:[a-z0-9]+))?)(?::(?<customFormat>[a-z0-9]+))?(?<suffix>[- ._)\]]*)\}",
                                                             RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex PartRegex = new Regex(@"\{(?<prefix>[^{]*?)(?<token1>PartNumber|PartCount)(?::(?<customFormat1>[a-z0-9]+))?(?<separator>.*(?=PartNumber|PartCount))?((?<token2>PartNumber|PartCount)(?::(?<customFormat2>[a-z0-9]+))?)?(?<suffix>[^}]*)\}",
                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex SeasonEpisodePatternRegex = new Regex(@"(?<separator>(?<=})[- ._]+?)?(?<seasonEpisode>s?{season(?:\:0+)?}(?<episodeSeparator>[- ._]?[ex])(?<episode>{episode(?:\:0+)?}))(?<separator>[- ._]+?(?={))?",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex ResearcherNameRegex = new Regex(@"(?<token>\{(?:Author|Researcher)(?<separator>[- ._])(Clean)?(Sort|Last)?Name(The)?\})",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static readonly Regex WorkTitleRegex = new Regex(@"(?<token>\{(?:Book|Work)(?<separator>[- ._])(?:(Clean|Short)?Title(The)?(NoSub)?|Citekey)\})",
                                                                            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex FileNameCleanupRegex = new Regex(@"([- ._])(\1)+", RegexOptions.Compiled);
        private static readonly Regex TrimSeparatorsRegex = new Regex(@"[- ._]$", RegexOptions.Compiled);

        private static readonly Regex ScenifyRemoveChars = new Regex(@"(?<=\s)(,|<|>|\/|\\|;|:|'|""|\||`|~|!|\?|@|$|%|^|\*|-|_|=){1}(?=\s)|('|:|\?|,)(?=(?:(?:s|m)\s)|\s|$)|(\(|\)|\[|\]|\{|\})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ScenifyReplaceChars = new Regex(@"[\/]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex TitlePrefixRegex = new Regex(@"^(The|An|A) (.*?)((?: *\([^)]+\))*)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public FileNameBuilder(INamingConfigService namingConfigService,
                               IQualityDefinitionService qualityDefinitionService,
                               ICacheManager cacheManager,
                               ICustomFormatCalculationService formatCalculator,
                               Logger logger)
        {
            _namingConfigService = namingConfigService;
            _qualityDefinitionService = qualityDefinitionService;
            _formatCalculator = formatCalculator;
            _trackFormatCache = cacheManager.GetCache<WorkFormat[]>(GetType(), "bookFormat");
            _logger = logger;
        }

        public string BuildWorkFileName(Researcher researcher, WorkVersion workVersion, WorkFile workFile, NamingConfig namingConfig = null, List<CustomFormat> customFormats = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            if (!namingConfig.RenameWorks)
            {
                return GetOriginalFileName(workFile);
            }

            if (namingConfig.StandardWorkFormat.IsNullOrWhiteSpace())
            {
                throw new NamingFormatException("File name format cannot be empty");
            }

            var pattern = namingConfig.StandardWorkFormat;

            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddResearcherTokens(tokenHandlers, researcher);
            AddWorkTokens(tokenHandlers, workVersion);
            AddWorkTokens(tokenHandlers, WorkFields.From(researcher, workVersion));
            AddWorkFileTokens(tokenHandlers, workFile);
            AddQualityTokens(tokenHandlers, researcher, workFile);
            AddMediaInfoTokens(tokenHandlers, workFile);
            AddCustomFormats(tokenHandlers, researcher, workFile, customFormats);

            var splitPatterns = pattern.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            var components = new List<string>();

            foreach (var s in splitPatterns)
            {
                var splitPattern = s;

                var component = ReplacePartTokens(splitPattern, tokenHandlers, namingConfig).Trim();
                component = ReplaceTokens(component, tokenHandlers, namingConfig).Trim();

                component = FileNameCleanupRegex.Replace(component, match => match.Captures[0].Value[0].ToString());
                component = TrimSeparatorsRegex.Replace(component, string.Empty);

                if (component.IsNotNullOrWhiteSpace())
                {
                    components.Add(component);
                }
            }

            return Path.Combine(components.ToArray());
        }

        public string BuildWorkFilePath(Researcher researcher, WorkVersion workVersion, string fileName, string extension)
        {
            Ensure.That(extension, () => extension).IsNotNullOrWhiteSpace();

            var path = BuildWorkPath(researcher);

            return Path.Combine(path, fileName + extension);
        }

        public string BuildWorkPath(Researcher researcher)
        {
            return researcher.Path;
        }

        public BasicNamingConfig GetBasicNamingConfig(NamingConfig nameSpec)
        {
            var trackFormat = GetTrackFormat(nameSpec.StandardWorkFormat).LastOrDefault();

            if (trackFormat == null)
            {
                return new BasicNamingConfig();
            }

            var basicNamingConfig = new BasicNamingConfig
            {
                Separator = trackFormat.Separator
            };

            var titleTokens = TitleRegex.Matches(nameSpec.StandardWorkFormat);

            foreach (Match match in titleTokens)
            {
                var separator = match.Groups["separator"].Value;
                var token = match.Groups["token"].Value;

                if (!separator.Equals(" "))
                {
                    basicNamingConfig.ReplaceSpaces = true;
                }

                if (token.StartsWith("{Author", StringComparison.InvariantCultureIgnoreCase) ||
                    token.StartsWith("{Researcher", StringComparison.InvariantCultureIgnoreCase))
                {
                    basicNamingConfig.IncludeResearcherName = true;
                }

                if (token.StartsWith("{Book", StringComparison.InvariantCultureIgnoreCase) ||
                    token.StartsWith("{Work", StringComparison.InvariantCultureIgnoreCase))
                {
                    basicNamingConfig.IncludeWorkTitle = true;
                }

                if (token.StartsWith("{Quality", StringComparison.InvariantCultureIgnoreCase))
                {
                    basicNamingConfig.IncludeQuality = true;
                }
            }

            return basicNamingConfig;
        }

        public string GetResearcherFolder(Researcher researcher, NamingConfig namingConfig = null)
        {
            if (namingConfig == null)
            {
                namingConfig = _namingConfigService.GetConfig();
            }

            var pattern = namingConfig.ResearcherFolderFormat;
            var tokenHandlers = new Dictionary<string, Func<TokenMatch, string>>(FileNameBuilderTokenEqualityComparer.Instance);

            AddResearcherTokens(tokenHandlers, researcher);

            var splitPatterns = pattern.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            var components = new List<string>();

            foreach (var s in splitPatterns)
            {
                var splitPattern = s;

                var component = ReplaceTokens(splitPattern, tokenHandlers, namingConfig);
                component = CleanFolderName(component);

                if (component.IsNotNullOrWhiteSpace())
                {
                    components.Add(component);
                }
            }

            return Path.Combine(components.ToArray());
        }

        public static string CleanTitle(string title)
        {
            title = title.Replace("&", "and");
            title = ScenifyReplaceChars.Replace(title, " ");
            title = ScenifyRemoveChars.Replace(title, string.Empty);

            return title;
        }

        public static string TitleThe(string title)
        {
            return TitlePrefixRegex.Replace(title, "$2, $1$3");
        }

        public static string CleanFileName(string name)
        {
            return CleanFileName(name, NamingConfig.Default);
        }

        public static string CleanFolderName(string name)
        {
            name = FileNameCleanupRegex.Replace(name, match => match.Captures[0].Value[0].ToString());

            return name.Trim(' ', '.');
        }

        private void AddResearcherTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Researcher researcher)
        {
            tokenHandlers["{Author Name}"] = m => researcher.Name;
            tokenHandlers["{Author CleanName}"] = m => CleanTitle(researcher.Name);
            tokenHandlers["{Author NameThe}"] = m => TitleThe(researcher.Name);
            tokenHandlers["{Author SortName}"] = m => researcher?.Metadata?.Value?.NameLastFirst ?? string.Empty;
            tokenHandlers["{Author NameFirstCharacter}"] = m => TitleThe(researcher.Name).Substring(0, 1).FirstCharToUpper();

            if (researcher.Metadata.Value.Disambiguation != null)
            {
                tokenHandlers["{Author Disambiguation}"] = m => researcher.Metadata.Value.Disambiguation;
            }

            AddAliases(tokenHandlers, "Author", "Researcher");
            tokenHandlers["{Researcher LastName}"] = m => WorkFields.LastName(researcher);
        }

        // The paper tokens (#44) use the new terms; the Readarr names stay as hidden aliases so
        // existing formats keep working: {Author Name} = {Researcher Name}, {Book Title} = {Work Title}
        private static void AddAliases(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, string oldPrefix, string newPrefix)
        {
            foreach (var token in tokenHandlers.Keys.Where(k => k.StartsWith("{" + oldPrefix + " ")).ToList())
            {
                tokenHandlers["{" + newPrefix + token.Substring(oldPrefix.Length + 1)] = tokenHandlers[token];
            }
        }

        // File-safe views of the work's paper fields
        private void AddWorkTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, WorkFields fields)
        {
            AddAliases(tokenHandlers, "Book", "Work");

            tokenHandlers["{Work ShortTitle}"] = m => fields.TitleShort;
            tokenHandlers["{Work FirstAuthor}"] = m => fields.FirstAuthorLastName;

            // A work without an author list has no key yet, and a file still needs a name
            tokenHandlers["{Work Citekey}"] = m => fields.Citekey ?? fields.OpenAlexId ?? string.Empty;
            tokenHandlers["{Work Year}"] = m => fields.IssuedYear?.ToString() ?? "n.d.";
            tokenHandlers["{Work Doi}"] = m => ForFileName(fields.Doi);
            tokenHandlers["{Work ArxivId}"] = m => ForFileName(fields.ArxivId);
            tokenHandlers["{Work Type}"] = m => WorkTypeName(fields.Type);
            tokenHandlers["{Work OpenAlexId}"] = m => fields.OpenAlexId ?? string.Empty;
            tokenHandlers["{Venue}"] = m => fields.ContainerTitle ?? string.Empty;
        }

        // DOIs and old-style arXiv IDs contain '/', which can't be in a file name
        private static string ForFileName(string id)
        {
            return id?.Replace('/', '_') ?? string.Empty;
        }

        // OpenAlex work types are lowercase codes: conference-paper -> Conference paper
        private static string WorkTypeName(string workType)
        {
            if (workType.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var name = workType.Replace('-', ' ');

            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        private void AddWorkTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, WorkVersion workVersion)
        {
            tokenHandlers["{Book Title}"] = m => workVersion.Title;
            tokenHandlers["{Book CleanTitle}"] = m => CleanTitle(workVersion.Title);
            tokenHandlers["{Book TitleThe}"] = m => TitleThe(workVersion.Title);

            var (titleNoSub, subtitle) = workVersion.Title.SplitWorkTitle(workVersion.Work.Value.ResearcherMetadata.Value.Name);

            tokenHandlers["{Book TitleNoSub}"] = m => titleNoSub;
            tokenHandlers["{Book CleanTitleNoSub}"] = m => CleanTitle(titleNoSub);
            tokenHandlers["{Book TitleTheNoSub}"] = m => TitleThe(titleNoSub);

            tokenHandlers["{Book Subtitle}"] = m => subtitle;
            tokenHandlers["{Book CleanSubtitle}"] = m => CleanTitle(subtitle);
            tokenHandlers["{Book SubtitleThe}"] = m => TitleThe(subtitle);

            var collectionLinks = workVersion.Work.Value.CollectionLinks.Value;
            if (collectionLinks.Any())
            {
                var primaryCollection = collectionLinks.OrderBy(x => x.CollectionPosition).First();
                var collectionTitle = primaryCollection.Collection?.Value?.Title + (primaryCollection.Position.IsNotNullOrWhiteSpace() ? $" #{primaryCollection.Position}" : string.Empty);

                tokenHandlers["{Book Series}"] = m => primaryCollection.Collection.Value.Title;
                tokenHandlers["{Book SeriesPosition}"] = m => primaryCollection.Position;
                tokenHandlers["{Book SeriesTitle}"] = m => collectionTitle;
            }

            if (workVersion.Disambiguation != null)
            {
                tokenHandlers["{Book Disambiguation}"] = m => workVersion.Disambiguation;
            }

            if (workVersion.ReleaseDate.HasValue)
            {
                tokenHandlers["{Release Year}"] = m => workVersion.ReleaseDate.Value.Year.ToString();
            }
            else if (workVersion.Work.Value.ReleaseDate.HasValue)
            {
                tokenHandlers["{Release Year}"] = m => workVersion.Work.Value.ReleaseDate.Value.Year.ToString();
            }
            else
            {
                tokenHandlers["{Release Year}"] = m => "Unknown";
            }

            if (workVersion.ReleaseDate.HasValue)
            {
                tokenHandlers["{Edition Year}"] = m => workVersion.ReleaseDate.Value.Year.ToString();
            }
            else
            {
                tokenHandlers["{Edition Year}"] = m => "Unknown";
            }

            if (workVersion.Work.Value.ReleaseDate.HasValue)
            {
                tokenHandlers["{Release YearFirst}"] = m => workVersion.Work.Value.ReleaseDate.Value.Year.ToString();
            }
            else
            {
                tokenHandlers["{Release YearFirst}"] = m => "Unknown";
            }
        }

        private void AddWorkFileTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, WorkFile workFile)
        {
            tokenHandlers["{Original Title}"] = m => GetOriginalTitle(workFile);
            tokenHandlers["{Original Filename}"] = m => GetOriginalFileName(workFile);
            tokenHandlers["{Release Group}"] = m => workFile.ReleaseGroup ?? m.DefaultValue("Scholarr");

            if (workFile.PartCount > 1)
            {
                tokenHandlers["{PartNumber}"] = m => workFile.Part.ToString(m.CustomFormat);
                tokenHandlers["{PartCount}"] = m => workFile.PartCount.ToString(m.CustomFormat);
            }
        }

        private void AddQualityTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Researcher researcher, WorkFile workFile)
        {
            var qualityTitle = _qualityDefinitionService.Get(workFile.Quality.Quality).Title;
            var qualityProper = GetQualityProper(workFile.Quality);

            //var qualityReal = GetQualityReal(author, bookFile.Quality);
            tokenHandlers["{Quality Full}"] = m => string.Format("{0}", qualityTitle);
            tokenHandlers["{Quality Title}"] = m => qualityTitle;
            tokenHandlers["{Quality Proper}"] = m => qualityProper;

            // Which version the file is (#52): Preprint, Accepted or Published, empty when unknown;
            // {Version} is a preprint's arXiv version, e.g. v3
            tokenHandlers["{Version Type}"] = m => VersionTypeName(workFile.Quality.Quality);
            tokenHandlers["{Version}"] = m => workFile.Quality.ArxivVersionLabel();

            //tokenHandlers["{Quality Real}"] = m => qualityReal;
        }

        private void AddMediaInfoTokens(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, WorkFile workFile)
        {
            if (workFile.MediaInfo == null)
            {
                _logger.Trace("Media info is unavailable for {0}", workFile);

                return;
            }

            var audioCodec = MediaInfoFormatter.FormatAudioCodec(workFile.MediaInfo);
            var audioChannels = MediaInfoFormatter.FormatAudioChannels(workFile.MediaInfo);
            var audioChannelsFormatted = audioChannels > 0 ?
                                audioChannels.ToString("F1", CultureInfo.InvariantCulture) :
                                string.Empty;

            tokenHandlers["{MediaInfo AudioCodec}"] = m => audioCodec;
            tokenHandlers["{MediaInfo AudioChannels}"] = m => audioChannelsFormatted;
            tokenHandlers["{MediaInfo AudioBitRate}"] = m => MediaInfoFormatter.FormatAudioBitrate(workFile.MediaInfo);
            tokenHandlers["{MediaInfo AudioBitsPerSample}"] = m => MediaInfoFormatter.FormatAudioBitsPerSample(workFile.MediaInfo);
            tokenHandlers["{MediaInfo AudioSampleRate}"] = m => MediaInfoFormatter.FormatAudioSampleRate(workFile.MediaInfo);
        }

        private void AddCustomFormats(Dictionary<string, Func<TokenMatch, string>> tokenHandlers, Researcher researcher, WorkFile workFile, List<CustomFormat> customFormats = null)
        {
            if (customFormats == null)
            {
                workFile.Researcher = researcher;
                customFormats = _formatCalculator.ParseCustomFormat(workFile, researcher);
            }

            tokenHandlers["{Custom Formats}"] = m => string.Join(" ", customFormats.Where(x => x.IncludeCustomFormatWhenRenaming));
        }

        private string ReplaceTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig)
        {
            return TitleRegex.Replace(pattern, match => ReplaceToken(match, tokenHandlers, namingConfig));
        }

        private string ReplaceToken(Match match, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig)
        {
            var tokenMatch = new TokenMatch
            {
                RegexMatch = match,
                Prefix = match.Groups["prefix"].Value,
                Separator = match.Groups["separator"].Value,
                Suffix = match.Groups["suffix"].Value,
                Token = match.Groups["token"].Value,
                CustomFormat = match.Groups["customFormat"].Value
            };

            if (tokenMatch.CustomFormat.IsNullOrWhiteSpace())
            {
                tokenMatch.CustomFormat = null;
            }

            var tokenHandler = tokenHandlers.GetValueOrDefault(tokenMatch.Token, m => string.Empty);

            var replacementText = tokenHandler(tokenMatch).Trim();

            if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsLower(t)))
            {
                replacementText = replacementText.ToLower();
            }
            else if (tokenMatch.Token.All(t => !char.IsLetter(t) || char.IsUpper(t)))
            {
                replacementText = replacementText.ToUpper();
            }

            if (!tokenMatch.Separator.IsNullOrWhiteSpace())
            {
                replacementText = replacementText.Replace(" ", tokenMatch.Separator);
            }

            replacementText = CleanFileName(replacementText, namingConfig);

            if (!replacementText.IsNullOrWhiteSpace())
            {
                replacementText = tokenMatch.Prefix + replacementText + tokenMatch.Suffix;
            }

            return replacementText;
        }

        private string ReplacePartTokens(string pattern, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig)
        {
            return PartRegex.Replace(pattern, match => ReplacePartToken(match, tokenHandlers, namingConfig));
        }

        private string ReplacePartToken(Match match, Dictionary<string, Func<TokenMatch, string>> tokenHandlers, NamingConfig namingConfig)
        {
            var tokenHandler = tokenHandlers.GetValueOrDefault($"{{{match.Groups["token1"].Value}}}", m => string.Empty);

            var tokenText1 = tokenHandler(new TokenMatch { CustomFormat = match.Groups["customFormat1"].Success ? match.Groups["customFormat1"].Value : "0" });

            if (tokenText1 == string.Empty)
            {
                return string.Empty;
            }

            var prefix = match.Groups["prefix"].Value;

            var tokenText2 = string.Empty;

            var separator = match.Groups["separator"].Success ? match.Groups["separator"].Value : string.Empty;

            var suffix = match.Groups["suffix"].Value;

            if (match.Groups["token2"].Success)
            {
                tokenHandler = tokenHandlers.GetValueOrDefault($"{{{match.Groups["token2"].Value}}}", m => string.Empty);

                tokenText2 = tokenHandler(new TokenMatch { CustomFormat = match.Groups["customFormat2"].Success ? match.Groups["customFormat2"].Value : "0" });
            }

            return $"{prefix}{tokenText1}{separator}{tokenText2}{suffix}";
        }

        private WorkFormat[] GetTrackFormat(string pattern)
        {
            return _trackFormatCache.Get(pattern, () => SeasonEpisodePatternRegex.Matches(pattern).OfType<Match>()
                .Select(match => new WorkFormat
                {
                    WorkSeparator = match.Groups["episodeSeparator"].Value,
                    Separator = match.Groups["separator"].Value,
                    WorkPattern = match.Groups["episode"].Value,
                }).ToArray());
        }

        public static string VersionTypeName(Quality quality)
        {
            if (quality == Quality.PreprintPDF)
            {
                return "Preprint";
            }

            if (quality == Quality.AcceptedPDF)
            {
                return "Accepted";
            }

            return quality == Quality.PublishedPDF ? "Published" : string.Empty;
        }

        // A preprint's revision is its arXiv version (#52), not a PROPER or REPACK
        private string GetQualityProper(QualityModel quality)
        {
            if (quality.Revision.Version > 1 && quality.Quality != Quality.PreprintPDF)
            {
                if (quality.Revision.IsRepack)
                {
                    return "Repack";
                }

                return "Proper";
            }

            return string.Empty;
        }

        private string GetOriginalTitle(WorkFile workFile)
        {
            if (workFile.SceneName.IsNullOrWhiteSpace())
            {
                return GetOriginalFileName(workFile);
            }

            return workFile.SceneName;
        }

        private string GetOriginalFileName(WorkFile workFile)
        {
            return Path.GetFileNameWithoutExtension(workFile.Path);
        }

        private static string CleanFileName(string name, NamingConfig namingConfig)
        {
            var result = name;
            string[] badCharacters = { "\\", "/", "<", ">", "?", "*", "|", "\"" };
            string[] goodCharacters = { "+", "+", "", "", "!", "-", "", "" };

            if (namingConfig.ReplaceIllegalCharacters)
            {
                // Smart replaces a colon followed by a space with space dash space for a better appearance
                if (namingConfig.ColonReplacementFormat == ColonReplacementFormat.Smart)
                {
                    result = result.Replace(": ", " - ");
                    result = result.Replace(":", "-");
                }
                else
                {
                    var replacement = string.Empty;

                    switch (namingConfig.ColonReplacementFormat)
                    {
                        case ColonReplacementFormat.Dash:
                            replacement = "-";
                            break;
                        case ColonReplacementFormat.SpaceDash:
                            replacement = " -";
                            break;
                        case ColonReplacementFormat.SpaceDashSpace:
                            replacement = " - ";
                            break;
                    }

                    result = result.Replace(":", replacement);
                }
            }
            else
            {
                result = result.Replace(":", string.Empty);
            }

            for (var i = 0; i < badCharacters.Length; i++)
            {
                result = result.Replace(badCharacters[i], namingConfig.ReplaceIllegalCharacters ? goodCharacters[i] : string.Empty);
            }

            return result.TrimStart(' ', '.').TrimEnd(' ');
        }
    }

    internal sealed class TokenMatch
    {
        public Match RegexMatch { get; set; }
        public string Prefix { get; set; }
        public string Separator { get; set; }
        public string Suffix { get; set; }
        public string Token { get; set; }
        public string CustomFormat { get; set; }

        public string DefaultValue(string defaultValue)
        {
            if (string.IsNullOrEmpty(Prefix) && string.IsNullOrEmpty(Suffix))
            {
                return defaultValue;
            }
            else
            {
                return string.Empty;
            }
        }
    }

    public enum ColonReplacementFormat
    {
        Delete = 0,
        Dash = 1,
        SpaceDash = 2,
        SpaceDashSpace = 3,
        Smart = 4
    }
}
