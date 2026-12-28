using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Blocklisting;
using Scholarr.Core.Books;
using Scholarr.Core.History;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.CustomFormats
{
    public interface ICustomFormatCalculationService
    {
        List<CustomFormat> ParseCustomFormat(RemoteWork remoteWork, long size);
        List<CustomFormat> ParseCustomFormat(WorkFile workFile, Researcher artist);
        List<CustomFormat> ParseCustomFormat(WorkFile workFile);
        List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Researcher artist);
        List<CustomFormat> ParseCustomFormat(EntityHistory history, Researcher artist);
        List<CustomFormat> ParseCustomFormat(LocalWork localWork);
    }

    public class CustomFormatCalculationService : ICustomFormatCalculationService
    {
        private readonly ICustomFormatService _formatService;
        private readonly Logger _logger;

        public CustomFormatCalculationService(ICustomFormatService formatService, Logger logger)
        {
            _formatService = formatService;
            _logger = logger;
        }

        public List<CustomFormat> ParseCustomFormat(RemoteWork remoteWork, long size)
        {
            var input = new CustomFormatInput
            {
                WorkInfo = remoteWork.ParsedWorkInfo,
                Researcher = remoteWork.Researcher,
                Size = size,
                IndexerFlags = remoteWork.Release?.IndexerFlags ?? 0
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(WorkFile workFile, Researcher researcher)
        {
            return ParseCustomFormat(workFile, researcher, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(WorkFile workFile)
        {
            return ParseCustomFormat(workFile, workFile.Researcher.Value, _formatService.All());
        }

        public List<CustomFormat> ParseCustomFormat(Blocklist blocklist, Researcher researcher)
        {
            var parsed = Parser.Parser.ParseWorkTitle(blocklist.SourceTitle);

            var workInfo = new ParsedWorkInfo
            {
                ResearcherName = researcher.Name,
                ReleaseTitle = parsed?.ReleaseTitle ?? blocklist.SourceTitle,
                Quality = blocklist.Quality,
                ReleaseGroup = parsed?.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                WorkInfo = workInfo,
                Researcher = researcher,
                Size = blocklist.Size ?? 0,
                IndexerFlags = blocklist.IndexerFlags
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(EntityHistory history, Researcher researcher)
        {
            var parsed = Parser.Parser.ParseWorkTitle(history.SourceTitle);

            long.TryParse(history.Data.GetValueOrDefault("size"), out var size);
            Enum.TryParse(history.Data.GetValueOrDefault("indexerFlags"), true, out IndexerFlags indexerFlags);

            var workInfo = new ParsedWorkInfo
            {
                ResearcherName = researcher.Name,
                ReleaseTitle = parsed?.ReleaseTitle ?? history.SourceTitle,
                Quality = history.Quality,
                ReleaseGroup = parsed?.ReleaseGroup,
            };

            var input = new CustomFormatInput
            {
                WorkInfo = workInfo,
                Researcher = researcher,
                Size = size,
                IndexerFlags = indexerFlags
            };

            return ParseCustomFormat(input);
        }

        public List<CustomFormat> ParseCustomFormat(LocalWork localWork)
        {
            var workInfo = new ParsedWorkInfo
            {
                ResearcherName = localWork.Researcher.Name,
                ReleaseTitle = localWork.SceneName,
                Quality = localWork.Quality,
                ReleaseGroup = localWork.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                WorkInfo = workInfo,
                Researcher = localWork.Researcher,
                Size = localWork.Size,
                IndexerFlags = localWork.IndexerFlags,
            };

            return ParseCustomFormat(input);
        }

        private List<CustomFormat> ParseCustomFormat(CustomFormatInput input)
        {
            return ParseCustomFormat(input, _formatService.All());
        }

        private static List<CustomFormat> ParseCustomFormat(CustomFormatInput input, List<CustomFormat> allCustomFormats)
        {
            var matches = new List<CustomFormat>();

            foreach (var customFormat in allCustomFormats)
            {
                var specificationMatches = customFormat.Specifications
                    .GroupBy(t => t.GetType())
                    .Select(g => new SpecificationMatchesGroup
                    {
                        Matches = g.ToDictionary(t => t, t => t.IsSatisfiedBy(input))
                    })
                    .ToList();

                if (specificationMatches.All(x => x.DidMatch))
                {
                    matches.Add(customFormat);
                }
            }

            return matches.OrderBy(x => x.Name).ToList();
        }

        private List<CustomFormat> ParseCustomFormat(WorkFile workFile, Researcher researcher, List<CustomFormat> allCustomFormats)
        {
            var releaseTitle = string.Empty;

            if (workFile.SceneName.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using scene name for release title: {0}", workFile.SceneName);
                releaseTitle = workFile.SceneName;
            }
            else if (workFile.OriginalFilePath.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using original file path for release title: {0}", workFile.OriginalFilePath);
                releaseTitle = workFile.OriginalFilePath;
            }
            else if (workFile.Path.IsNotNullOrWhiteSpace())
            {
                _logger.Trace("Using path for release title: {0}", Path.GetFileName(workFile.Path));
                releaseTitle = Path.GetFileName(workFile.Path);
            }

            var workInfo = new ParsedWorkInfo
            {
                ResearcherName = researcher.Name,
                ReleaseTitle = releaseTitle,
                Quality = workFile.Quality,
                ReleaseGroup = workFile.ReleaseGroup
            };

            var input = new CustomFormatInput
            {
                WorkInfo = workInfo,
                Researcher = researcher,
                Size = workFile.Size,
                IndexerFlags = workFile.IndexerFlags,
                Filename = Path.GetFileName(workFile.Path)
            };

            return ParseCustomFormat(input, allCustomFormats);
        }
    }
}
