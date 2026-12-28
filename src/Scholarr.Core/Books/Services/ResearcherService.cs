using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Cache;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Books
{
    public interface IResearcherService
    {
        Researcher GetResearcher(int researcherId);
        Researcher GetResearcherByMetadataId(int researcherMetadataId);
        List<Researcher> GetResearchers(IEnumerable<int> researcherIds);
        Researcher AddResearcher(Researcher newResearcher, bool doRefresh);
        List<Researcher> AddResearchers(List<Researcher> newResearchers, bool doRefresh);
        Researcher FindById(string foreignResearcherId);
        Researcher FindByName(string title);
        Researcher FindByNameInexact(string title);
        List<Researcher> GetCandidates(string title);
        List<Researcher> GetReportCandidates(string reportTitle);
        void DeleteResearcher(int researcherId, bool deleteFiles, bool addImportListExclusion = false);
        List<Researcher> GetAllResearchers();
        Dictionary<int, List<int>> GetAllResearcherTags();
        List<Researcher> AllForTag(int tagId);
        Researcher UpdateResearcher(Researcher researcher);
        List<Researcher> UpdateResearchers(List<Researcher> researchers, bool useExistingRelativeFolder);
        Dictionary<int, string> AllResearcherPaths();
        bool ResearcherPathExists(string folder);
        void RemoveAddOptions(Researcher researcher);
    }

    public class ResearcherService : IResearcherService
    {
        private readonly IResearcherRepository _researcherRepository;
        private readonly IEventAggregator _eventAggregator;
        private readonly IBuildResearcherPaths _researcherPathBuilder;
        private readonly Logger _logger;
        private readonly ICached<List<Researcher>> _cache;

        public ResearcherService(IResearcherRepository researcherRepository,
                             IEventAggregator eventAggregator,
                             IBuildResearcherPaths researcherPathBuilder,
                             ICacheManager cacheManager,
                             Logger logger)
        {
            _researcherRepository = researcherRepository;
            _eventAggregator = eventAggregator;
            _researcherPathBuilder = researcherPathBuilder;
            _cache = cacheManager.GetRollingCache<List<Researcher>>(GetType(), "authorcache", TimeSpan.FromSeconds(30));
            _logger = logger;
        }

        public Researcher AddResearcher(Researcher newResearcher, bool doRefresh)
        {
            _researcherRepository.Insert(newResearcher);
            _cache.Clear();
            _eventAggregator.PublishEvent(new ResearcherAddedEvent(GetResearcher(newResearcher.Id), doRefresh));

            return newResearcher;
        }

        public List<Researcher> AddResearchers(List<Researcher> newResearchers, bool doRefresh)
        {
            _researcherRepository.InsertMany(newResearchers);
            _cache.Clear();
            _eventAggregator.PublishEvent(new ResearchersImportedEvent(newResearchers.Select(s => s.Id).ToList(), doRefresh));

            return newResearchers;
        }

        public bool ResearcherPathExists(string folder)
        {
            return _researcherRepository.ResearcherPathExists(folder);
        }

        public void DeleteResearcher(int researcherId, bool deleteFiles, bool addImportListExclusion = false)
        {
            var researcher = _researcherRepository.Get(researcherId);
            _eventAggregator.PublishEvent(new ResearcherDeletingEvent(researcher, deleteFiles));
            _researcherRepository.Delete(researcherId);

            // After the change: handing over shared works reads the list just before (#135)
            _cache.Clear();
            _eventAggregator.PublishEvent(new ResearcherDeletedEvent(researcher, deleteFiles, addImportListExclusion));
        }

        public Researcher FindById(string foreignResearcherId)
        {
            return _researcherRepository.FindById(foreignResearcherId);
        }

        public Researcher FindByName(string title)
        {
            return _researcherRepository.FindByName(title.CleanResearcherName());
        }

        public List<Tuple<Func<Researcher, string, double>, string>> ResearcherScoringFunctions(string title, string cleanTitle)
        {
            Func<Func<Researcher, string, double>, string, Tuple<Func<Researcher, string, double>, string>> tc = Tuple.Create;
            var scoringFunctions = new List<Tuple<Func<Researcher, string, double>, string>>
            {
                tc((a, t) => a.Metadata.Value.Name.FuzzyMatch(t), title),
                tc((a, t) => a.Metadata.Value.NameLastFirst.FuzzyMatch(t), title)
            };

            return scoringFunctions;
        }

        public Researcher FindByNameInexact(string title)
        {
            var researchers = GetAllResearchers();

            foreach (var func in ResearcherScoringFunctions(title, title.CleanResearcherName()))
            {
                var results = FindByStringInexact(researchers, func.Item1, func.Item2);
                if (results.Count == 1)
                {
                    return results[0];
                }
            }

            return null;
        }

        public List<Researcher> GetCandidates(string title)
        {
            var researchers = GetAllResearchers();
            var output = new List<Researcher>();

            foreach (var func in ResearcherScoringFunctions(title, title.CleanResearcherName()))
            {
                output.AddRange(FindByStringInexact(researchers, func.Item1, func.Item2));
            }

            return output.DistinctBy(x => x.Id).ToList();
        }

        public List<Tuple<Func<Researcher, string, double>, string>> ReportResearcherScoringFunctions(string reportTitle, string cleanReportTitle)
        {
            Func<Func<Researcher, string, double>, string, Tuple<Func<Researcher, string, double>, string>> tc = Tuple.Create;
            var scoringFunctions = new List<Tuple<Func<Researcher, string, double>, string>>
            {
                tc((a, t) => t.FuzzyMatch(a.Metadata.Value.Name, 0.6).Item3, reportTitle),
                tc((a, t) => t.FuzzyMatch(a.Metadata.Value.NameLastFirst, 0.6).Item3, reportTitle)
            };

            return scoringFunctions;
        }

        public List<Researcher> GetReportCandidates(string reportTitle)
        {
            var researchers = GetAllResearchers();
            var output = new List<Researcher>();

            foreach (var func in ReportResearcherScoringFunctions(reportTitle, reportTitle.CleanResearcherName()))
            {
                output.AddRange(FindByStringInexact(researchers, func.Item1, func.Item2));
            }

            return output.DistinctBy(x => x.Id).ToList();
        }

        private List<Researcher> FindByStringInexact(List<Researcher> researchers, Func<Researcher, string, double> scoreFunction, string title)
        {
            const double fuzzThreshold = 0.8;
            const double fuzzGap = 0.2;

            var sortedResearchers = researchers.Select(s => new
            {
                MatchProb = scoreFunction(s, title),
                Author = s
            })
                .ToList()
                .OrderByDescending(s => s.MatchProb)
                .ToList();

            return sortedResearchers.TakeWhile((x, i) => i == 0 || sortedResearchers[i - 1].MatchProb - x.MatchProb < fuzzGap)
                .TakeWhile((x, i) => x.MatchProb > fuzzThreshold || (i > 0 && sortedResearchers[i - 1].MatchProb > fuzzThreshold))
                .Select(x => x.Author)
                .ToList();
        }

        public List<Researcher> GetAllResearchers()
        {
            return _cache.Get("GetAllAuthors", () => _researcherRepository.All().ToList(), TimeSpan.FromSeconds(30));
        }

        public Dictionary<int, List<int>> GetAllResearcherTags()
        {
            return _researcherRepository.AllResearcherTags();
        }

        public Dictionary<int, string> AllResearcherPaths()
        {
            return _researcherRepository.AllResearcherPaths();
        }

        public List<Researcher> AllForTag(int tagId)
        {
            return GetAllResearchers().Where(s => s.Tags.Contains(tagId))
                                 .ToList();
        }

        public Researcher GetResearcher(int researcherId)
        {
            return _researcherRepository.Get(researcherId);
        }

        public Researcher GetResearcherByMetadataId(int researcherMetadataId)
        {
            return _researcherRepository.GetResearcherByMetadataId(researcherMetadataId);
        }

        public List<Researcher> GetResearchers(IEnumerable<int> researcherIds)
        {
            return _researcherRepository.Get(researcherIds).ToList();
        }

        public void RemoveAddOptions(Researcher researcher)
        {
            _researcherRepository.SetFields(researcher, s => s.AddOptions);
        }

        public Researcher UpdateResearcher(Researcher researcher)
        {
            var storedResearcher = GetResearcher(researcher.Id);

            // Never update AddOptions when updating a researcher, keep it the same as the existing stored researcher.
            researcher.AddOptions = storedResearcher.AddOptions;

            var updatedResearcher = _researcherRepository.Update(researcher);
            _cache.Clear();
            _eventAggregator.PublishEvent(new ResearcherEditedEvent(updatedResearcher, storedResearcher));

            return updatedResearcher;
        }

        public List<Researcher> UpdateResearchers(List<Researcher> researcher, bool useExistingRelativeFolder)
        {
            _logger.Debug("Updating {0} researcher", researcher.Count);

            foreach (var s in researcher)
            {
                _logger.Trace("Updating: {0}", s.Name);

                if (!s.RootFolderPath.IsNullOrWhiteSpace())
                {
                    s.Path = _researcherPathBuilder.BuildPath(s, useExistingRelativeFolder);

                    _logger.Trace("Changing path for {0} to {1}", s.Name, s.Path);
                }
                else
                {
                    _logger.Trace("Not changing path for: {0}", s.Name);
                }
            }

            _researcherRepository.UpdateMany(researcher);
            _cache.Clear();
            _logger.Debug("{0} researchers updated", researcher.Count);

            return researcher;
        }
    }
}
