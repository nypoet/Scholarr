using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Common.Serializer;
using Scholarr.Core.CustomFormats;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.Download.Aggregation;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.Parser;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Qualities;

namespace Scholarr.Core.DecisionEngine
{
    public interface IMakeDownloadDecision
    {
        List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false);
        List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase);
    }

    public class DownloadDecisionMaker : IMakeDownloadDecision
    {
        private readonly IEnumerable<IDecisionEngineSpecification> _specifications;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IParsingService _parsingService;
        private readonly IRemoteWorkAggregationService _aggregationService;
        private readonly Logger _logger;

        public DownloadDecisionMaker(IEnumerable<IDecisionEngineSpecification> specifications,
            IParsingService parsingService,
            ICustomFormatCalculationService formatService,
            IRemoteWorkAggregationService aggregationService,
            Logger logger)
        {
            _specifications = specifications;
            _parsingService = parsingService;
            _formatCalculator = formatService;
            _aggregationService = aggregationService;
            _logger = logger;
        }

        public List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false)
        {
            return GetWorkDecisions(reports).ToList();
        }

        public List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase)
        {
            return GetWorkDecisions(reports, false, searchCriteriaBase).ToList();
        }

        private IEnumerable<DownloadDecision> GetWorkDecisions(List<ReleaseInfo> reports, bool pushedRelease = false, SearchCriteriaBase searchCriteria = null)
        {
            if (reports.Any())
            {
                _logger.ProgressInfo("Processing {0} releases", reports.Count);
            }
            else
            {
                _logger.ProgressInfo("No results found");
            }

            var reportNumber = 1;

            foreach (var report in reports)
            {
                DownloadDecision decision = null;
                _logger.ProgressTrace("Processing release {0}/{1}", reportNumber, reports.Count);
                _logger.Debug("Processing release '{0}' from '{1}'", report.Title, report.Indexer);

                try
                {
                    var parsedWorkInfo = report is DirectReleaseInfo direct ?
                        direct.ToParsedWorkInfo() :
                        Parser.Parser.ParseWorkTitle(report.Title);

                    if (parsedWorkInfo == null)
                    {
                        if (searchCriteria != null)
                        {
                            parsedWorkInfo = Parser.Parser.ParseWorkTitleWithSearchCriteria(report.Title,
                                                                                              searchCriteria.Researcher,
                                                                                              searchCriteria.Works);
                        }
                        else
                        {
                            // try parsing fuzzy
                            parsedWorkInfo = _parsingService.ParseWorkTitleFuzzy(report.Title);
                        }
                    }

                    if (parsedWorkInfo != null && !parsedWorkInfo.ResearcherName.IsNullOrWhiteSpace())
                    {
                        var remoteWork = _parsingService.Map(parsedWorkInfo, searchCriteria);
                        remoteWork.Release = report;

                        _aggregationService.Augment(remoteWork);

                        // try parsing again using the search criteria, in case it parsed but parsed incorrectly
                        if ((remoteWork.Researcher == null || remoteWork.Works.Empty()) && searchCriteria != null)
                        {
                            _logger.Debug("Researcher/Work null for {0}, reparsing with search criteria", report.Title);
                            var parsedWorkInfoWithCriteria = Parser.Parser.ParseWorkTitleWithSearchCriteria(report.Title,
                                                                                                                searchCriteria.Researcher,
                                                                                                                searchCriteria.Works);

                            if (parsedWorkInfoWithCriteria != null && parsedWorkInfoWithCriteria.ResearcherName.IsNotNullOrWhiteSpace())
                            {
                                remoteWork = _parsingService.Map(parsedWorkInfoWithCriteria, searchCriteria);
                            }
                        }

                        remoteWork.Release = report;

                        // parse quality again with title and category if unknown
                        if (remoteWork.ParsedWorkInfo.Quality.Quality == Quality.Unknown)
                        {
                            remoteWork.ParsedWorkInfo.Quality = QualityParser.ParseQuality(report.Title, null, report.Categories);
                        }

                        if (remoteWork.Researcher == null)
                        {
                            decision = new DownloadDecision(remoteWork, new Rejection("Unknown Researcher"));

                            // shove in the searched researcher in case of forced download in interactive search
                            if (searchCriteria != null)
                            {
                                remoteWork.Researcher = searchCriteria.Researcher;
                                remoteWork.Works = searchCriteria.Works;
                            }
                        }
                        else if (remoteWork.Works.Empty())
                        {
                            decision = new DownloadDecision(remoteWork, new Rejection("Unable to parse works from release name"));
                            if (searchCriteria != null)
                            {
                                remoteWork.Works = searchCriteria.Works;
                            }
                        }
                        else
                        {
                            _aggregationService.Augment(remoteWork);

                            remoteWork.CustomFormats = _formatCalculator.ParseCustomFormat(remoteWork, remoteWork.Release.Size);
                            remoteWork.CustomFormatScore = remoteWork?.Researcher?.QualityProfile?.Value.CalculateCustomFormatScore(remoteWork.CustomFormats) ?? 0;

                            remoteWork.DownloadAllowed = remoteWork.Works.Any();
                            decision = GetDecisionForReport(remoteWork, searchCriteria);
                        }
                    }

                    if (searchCriteria != null)
                    {
                        if (parsedWorkInfo == null)
                        {
                            parsedWorkInfo = new ParsedWorkInfo
                            {
                                Quality = QualityParser.ParseQuality(report.Title, null, report.Categories)
                            };
                        }

                        if (parsedWorkInfo.ResearcherName.IsNullOrWhiteSpace())
                        {
                            var remoteWork = new RemoteWork
                            {
                                Release = report,
                                ParsedWorkInfo = parsedWorkInfo
                            };

                            decision = new DownloadDecision(remoteWork, new Rejection("Unable to parse release"));
                        }
                    }

                    if (searchCriteria != null)
                    {
                        if (parsedWorkInfo == null)
                        {
                            parsedWorkInfo = new ParsedWorkInfo
                            {
                                Quality = QualityParser.ParseQuality(report.Title, null, report.Categories)
                            };
                        }

                        if (parsedWorkInfo.ResearcherName.IsNullOrWhiteSpace())
                        {
                            var remoteWork = new RemoteWork
                            {
                                Release = report,
                                ParsedWorkInfo = parsedWorkInfo
                            };

                            decision = new DownloadDecision(remoteWork, new Rejection("Unable to parse release"));
                        }
                    }
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't process release.");

                    var remoteWork = new RemoteWork { Release = report };
                    decision = new DownloadDecision(remoteWork, new Rejection("Unexpected error processing release"));
                }

                reportNumber++;

                if (decision != null)
                {
                    var source = pushedRelease ? ReleaseSourceType.ReleasePush : ReleaseSourceType.Rss;

                    if (searchCriteria != null)
                    {
                        if (searchCriteria.InteractiveSearch)
                        {
                            source = ReleaseSourceType.InteractiveSearch;
                        }
                        else if (searchCriteria.UserInvokedSearch)
                        {
                            source = ReleaseSourceType.UserInvokedSearch;
                        }
                        else
                        {
                            source = ReleaseSourceType.Search;
                        }
                    }

                    decision.RemoteWork.ReleaseSource = source;

                    if (decision.Rejections.Any())
                    {
                        _logger.Debug("Release rejected for the following reasons: {0}", string.Join(", ", decision.Rejections));
                    }
                    else
                    {
                        _logger.Debug("Release accepted");
                    }

                    yield return decision;
                }
            }
        }

        private DownloadDecision GetDecisionForReport(RemoteWork remoteWork, SearchCriteriaBase searchCriteria = null)
        {
            var reasons = new Rejection[0];

            foreach (var specifications in _specifications.GroupBy(v => v.Priority).OrderBy(v => v.Key))
            {
                reasons = specifications.Select(c => EvaluateSpec(c, remoteWork, searchCriteria))
                                                        .Where(c => c != null)
                                                        .ToArray();

                if (reasons.Any())
                {
                    break;
                }
            }

            return new DownloadDecision(remoteWork, reasons.ToArray());
        }

        private Rejection EvaluateSpec(IDecisionEngineSpecification spec, RemoteWork remoteWork, SearchCriteriaBase searchCriteriaBase = null)
        {
            try
            {
                var result = spec.IsSatisfiedBy(remoteWork, searchCriteriaBase);

                if (!result.Accepted)
                {
                    return new Rejection(result.Reason, spec.Type);
                }
            }
            catch (NotImplementedException)
            {
                _logger.Trace("Spec " + spec.GetType().Name + " not implemented.");
            }
            catch (Exception e)
            {
                e.Data.Add("report", remoteWork.Release.ToJson());
                e.Data.Add("parsed", remoteWork.ParsedWorkInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", remoteWork.Release.Title);
                return new Rejection($"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }
    }
}
