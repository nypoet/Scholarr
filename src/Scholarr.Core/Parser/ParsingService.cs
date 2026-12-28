using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.Parser
{
    public interface IParsingService
    {
        Researcher GetResearcher(string title);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, SearchCriteriaBase searchCriteria = null);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int researcherId, IEnumerable<int> workIds);
        List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Researcher researcher, SearchCriteriaBase searchCriteria = null);

        ParsedWorkInfo ParseWorkTitleFuzzy(string title);

        // Music stuff here
        Work GetLocalWork(string filename, Researcher researcher);
    }

    public class ParsingService : IParsingService
    {
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public ParsingService(IResearcherService researcherService,
                              IWorkService workService,
                              IWorkVersionService workVersionService,
                              IMediaFileService mediaFileService,
                              Logger logger)
        {
            _workService = workService;
            _workVersionService = workVersionService;
            _researcherService = researcherService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public Researcher GetResearcher(string title)
        {
            var parsedWorkInfo = Parser.ParseWorkTitle(title);

            if (parsedWorkInfo != null && !parsedWorkInfo.ResearcherName.IsNullOrWhiteSpace())
            {
                title = parsedWorkInfo.ResearcherName;
            }

            var researcherInfo = _researcherService.FindByName(title);

            if (researcherInfo == null)
            {
                _logger.Debug("Trying inexact researcher match for {0}", title);
                researcherInfo = _researcherService.FindByNameInexact(title);
            }

            return researcherInfo;
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, SearchCriteriaBase searchCriteria = null)
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = parsedWorkInfo,
            };

            var known = FindKnownWork(parsedWorkInfo, searchCriteria);

            if (known != null)
            {
                remoteWork.Researcher = searchCriteria?.Researcher?.ResearcherMetadataId == known.ResearcherMetadataId ?
                    searchCriteria.Researcher :
                    _researcherService.GetResearcherByMetadataId(known.ResearcherMetadataId);
                remoteWork.Works = new List<Work> { known };

                return remoteWork;
            }

            var researcher = GetResearcher(parsedWorkInfo, searchCriteria);

            if (researcher == null)
            {
                return remoteWork;
            }

            remoteWork.Researcher = researcher;
            remoteWork.Works = GetWorks(parsedWorkInfo, researcher, searchCriteria);

            return remoteWork;
        }

        public List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Researcher researcher, SearchCriteriaBase searchCriteria = null)
        {
            var workTitle = parsedWorkInfo.WorkTitle;
            var result = new List<Work>();

            if (parsedWorkInfo.WorkTitle == null)
            {
                return new List<Work>();
            }

            var known = FindKnownWork(parsedWorkInfo, searchCriteria);

            if (known != null)
            {
                return new List<Work> { known };
            }

            Work workInfo = null;

            if (parsedWorkInfo.Discography)
            {
                if (parsedWorkInfo.DiscographyStart > 0)
                {
                    return _workService.ResearcherWorksBetweenDates(researcher,
                        new DateTime(parsedWorkInfo.DiscographyStart, 1, 1),
                        new DateTime(parsedWorkInfo.DiscographyEnd, 12, 31),
                        false);
                }

                if (parsedWorkInfo.DiscographyEnd > 0)
                {
                    return _workService.ResearcherWorksBetweenDates(researcher,
                        new DateTime(1800, 1, 1),
                        new DateTime(parsedWorkInfo.DiscographyEnd, 12, 31),
                        false);
                }

                return _workService.GetWorksByResearcher(researcher.Id);
            }

            if (searchCriteria != null)
            {
                var cleanTitle = Parser.CleanResearcherName(parsedWorkInfo.WorkTitle);
                workInfo = searchCriteria.Works.ExclusiveOrDefault(e => e.Title == workTitle || e.CleanTitle == cleanTitle);
            }

            if (workInfo == null)
            {
                // TODO: Search by Title and Year instead of just Title when matching
                workInfo = _workService.FindByTitle(researcher.ResearcherMetadataId, parsedWorkInfo.WorkTitle);
            }

            if (workInfo == null)
            {
                var workVersion = _workVersionService.FindByTitle(researcher.ResearcherMetadataId, parsedWorkInfo.WorkTitle);
                workInfo = workVersion?.Work.Value;
            }

            if (workInfo == null)
            {
                _logger.Debug("Trying inexact work match for {0}", parsedWorkInfo.WorkTitle);
                workInfo = _workService.FindByTitleInexact(researcher.ResearcherMetadataId, parsedWorkInfo.WorkTitle);
            }

            if (workInfo == null)
            {
                _logger.Debug("Trying inexact version match for {0}", parsedWorkInfo.WorkTitle);
                var workVersion = _workVersionService.FindByTitleInexact(researcher.ResearcherMetadataId, parsedWorkInfo.WorkTitle);
                workInfo = workVersion?.Work.Value;
            }

            if (workInfo != null)
            {
                result.Add(workInfo);
            }
            else
            {
                _logger.Debug("Unable to find {0}", parsedWorkInfo);
            }

            return result;
        }

        // A release that names its work by ID (#64) needs no title matching
        private Work FindKnownWork(ParsedWorkInfo parsedWorkInfo, SearchCriteriaBase searchCriteria)
        {
            if (parsedWorkInfo.ForeignWorkId.IsNullOrWhiteSpace())
            {
                return null;
            }

            return searchCriteria?.Works?.FirstOrDefault(b => b.ForeignWorkId == parsedWorkInfo.ForeignWorkId) ??
                   _workService.FindById(parsedWorkInfo.ForeignWorkId);
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int researcherId, IEnumerable<int> workIds)
        {
            return new RemoteWork
            {
                ParsedWorkInfo = parsedWorkInfo,
                Researcher = _researcherService.GetResearcher(researcherId),
                Works = _workService.GetWorks(workIds)
            };
        }

        private Researcher GetResearcher(ParsedWorkInfo parsedWorkInfo, SearchCriteriaBase searchCriteria)
        {
            Researcher researcher = null;

            if (searchCriteria != null)
            {
                if (searchCriteria.Researcher.CleanName == parsedWorkInfo.ResearcherName.CleanResearcherName())
                {
                    return searchCriteria.Researcher;
                }
            }

            researcher = _researcherService.FindByName(parsedWorkInfo.ResearcherName);

            if (researcher == null)
            {
                _logger.Debug("Trying inexact researcher match for {0}", parsedWorkInfo.ResearcherName);
                researcher = _researcherService.FindByNameInexact(parsedWorkInfo.ResearcherName);
            }

            if (researcher == null)
            {
                _logger.Debug("No matching researcher {0}", parsedWorkInfo.ResearcherName);
                return null;
            }

            return researcher;
        }

        public ParsedWorkInfo ParseWorkTitleFuzzy(string title)
        {
            var bestScore = 0.0;

            Researcher bestResearcher = null;
            Work bestWork = null;

            var possibleResearchers = _researcherService.GetReportCandidates(title);

            foreach (var researcher in possibleResearchers)
            {
                _logger.Trace($"Trying possible researcher {researcher}");

                var researcherMatch = title.FuzzyMatch(researcher.Metadata.Value.Name, 0.5);
                var possibleWorks = _workService.GetCandidates(researcher.ResearcherMetadataId, title);

                foreach (var work in possibleWorks)
                {
                    var workMatch = title.FuzzyMatch(work.Title, 0.5);
                    var score = (researcherMatch.Item3 + workMatch.Item3) / 2;

                    _logger.Trace($"Work {work} has score {score}");

                    if (score > bestScore)
                    {
                        bestResearcher = researcher;
                        bestWork = work;
                    }
                }

                var possibleWorkVersions = _workVersionService.GetCandidates(researcher.ResearcherMetadataId, title);
                foreach (var workVersion in possibleWorkVersions)
                {
                    var workVersionMatch = title.FuzzyMatch(workVersion.Title, 0.5);
                    var score = (researcherMatch.Item3 + workVersionMatch.Item3) / 2;

                    _logger.Trace($"Version {workVersion} has score {score}");

                    if (score > bestScore)
                    {
                        bestResearcher = researcher;
                        bestWork = workVersion.Work.Value;
                    }
                }
            }

            _logger.Trace($"Best match: {bestResearcher} {bestWork}");

            if (bestResearcher != null)
            {
                return Parser.ParseWorkTitleWithSearchCriteria(title, bestResearcher, new List<Work> { bestWork });
            }

            return null;
        }

        public Work GetLocalWork(string filename, Researcher researcher)
        {
            if (Path.HasExtension(filename))
            {
                filename = Path.GetDirectoryName(filename);
            }

            var tracksInWork = _mediaFileService.GetFilesByResearcher(researcher.Id)
                .FindAll(s => Path.GetDirectoryName(s.Path) == filename)
                .DistinctBy(s => s.VersionId)
                .ToList();

            return tracksInWork.Count == 1 ? _workService.GetWork(tracksInWork.First().VersionId) : null;
        }
    }
}
