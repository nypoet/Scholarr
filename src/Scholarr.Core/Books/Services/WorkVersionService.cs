using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Books
{
    public interface IWorkVersionService
    {
        WorkVersion GetWorkVersion(int id);
        WorkVersion GetWorkVersionByForeignWorkVersionId(string foreignWorkVersionId);
        List<WorkVersion> GetAllMonitoredWorkVersions();
        void InsertMany(List<WorkVersion> workVersions);
        void UpdateMany(List<WorkVersion> workVersions);
        void DeleteMany(List<WorkVersion> workVersions);
        List<WorkVersion> GetWorkVersionsForRefresh(int workId, List<string> foreignWorkVersionIds);
        List<WorkVersion> GetWorkVersionsByWork(int workId);
        List<WorkVersion> GetWorkVersionsByWork(IEnumerable<int> workIds);
        List<WorkVersion> GetWorkVersionsByResearcher(int researcherId);
        WorkVersion FindByTitle(int researcherMetadataId, string title);
        WorkVersion FindByTitleInexact(int researcherMetadataId, string title);
        List<WorkVersion> GetCandidates(int researcherMetadataId, string title);
        List<WorkVersion> SetMonitored(WorkVersion workVersion);
    }

    public class WorkVersionService : IWorkVersionService,
        IHandle<WorkDeletedEvent>
    {
        private readonly IWorkVersionRepository _workVersionRepository;
        private readonly IEventAggregator _eventAggregator;

        public WorkVersionService(IWorkVersionRepository workVersionRepository,
                              IEventAggregator eventAggregator)
        {
            _workVersionRepository = workVersionRepository;
            _eventAggregator = eventAggregator;
        }

        public WorkVersion GetWorkVersion(int id)
        {
            return _workVersionRepository.Get(id);
        }

        public WorkVersion GetWorkVersionByForeignWorkVersionId(string foreignWorkVersionId)
        {
            return _workVersionRepository.FindByForeignWorkVersionId(foreignWorkVersionId);
        }

        public List<WorkVersion> GetAllMonitoredWorkVersions()
        {
            return _workVersionRepository.GetAllMonitoredWorkVersions();
        }

        public void InsertMany(List<WorkVersion> workVersions)
        {
            _workVersionRepository.InsertMany(workVersions);
        }

        public void UpdateMany(List<WorkVersion> workVersions)
        {
            _workVersionRepository.UpdateMany(workVersions);
        }

        public void DeleteMany(List<WorkVersion> workVersions)
        {
            _workVersionRepository.DeleteMany(workVersions);
            foreach (var workVersion in workVersions)
            {
                _eventAggregator.PublishEvent(new WorkVersionDeletedEvent(workVersion));
            }
        }

        public List<WorkVersion> GetWorkVersionsForRefresh(int workId, List<string> foreignWorkVersionIds)
        {
            return _workVersionRepository.GetWorkVersionsForRefresh(workId, foreignWorkVersionIds);
        }

        public List<WorkVersion> GetWorkVersionsByWork(int workId)
        {
            return _workVersionRepository.FindByWork(new[] { workId });
        }

        public List<WorkVersion> GetWorkVersionsByWork(IEnumerable<int> workIds)
        {
            return _workVersionRepository.FindByWork(workIds);
        }

        public List<WorkVersion> GetWorkVersionsByResearcher(int researcherId)
        {
            return _workVersionRepository.FindByResearcher(researcherId);
        }

        public WorkVersion FindByTitle(int researcherMetadataId, string title)
        {
            return _workVersionRepository.FindByTitle(researcherMetadataId, title);
        }

        public WorkVersion FindByTitleInexact(int researcherMetadataId, string title)
        {
            var works = _workVersionRepository.FindByResearcherMetadataId(researcherMetadataId, true);

            foreach (var func in WorkVersionScoringFunctions(title))
            {
                var results = FindByStringInexact(works, func.Item1, func.Item2);
                if (results.Count == 1)
                {
                    return results[0];
                }
            }

            return null;
        }

        public List<WorkVersion> GetCandidates(int researcherMetadataId, string title)
        {
            var works = _workVersionRepository.FindByResearcherMetadataId(researcherMetadataId, true);
            var output = new List<WorkVersion>();

            foreach (var func in WorkVersionScoringFunctions(title))
            {
                output.AddRange(FindByStringInexact(works, func.Item1, func.Item2));
            }

            return output.DistinctBy(x => x.Id).ToList();
        }

        public List<WorkVersion> SetMonitored(WorkVersion workVersion)
        {
            return _workVersionRepository.SetMonitored(workVersion);
        }

        public void Handle(WorkDeletedEvent message)
        {
            var workVersions = GetWorkVersionsByWork(message.Work.Id);
            DeleteMany(workVersions);
        }

        private List<Tuple<Func<WorkVersion, string, double>, string>> WorkVersionScoringFunctions(string title)
        {
            Func<Func<WorkVersion, string, double>, string, Tuple<Func<WorkVersion, string, double>, string>> tc = Tuple.Create;
            var scoringFunctions = new List<Tuple<Func<WorkVersion, string, double>, string>>
            {
                tc((a, t) => a.Title.FuzzyMatch(t), title),
                tc((a, t) => a.Title.FuzzyMatch(t), title.RemoveBracketsAndContents().CleanResearcherName()),
                tc((a, t) => a.Title.FuzzyMatch(t), title.RemoveAfterDash().CleanResearcherName()),
                tc((a, t) => a.Title.FuzzyMatch(t), title.RemoveBracketsAndContents().RemoveAfterDash().CleanResearcherName()),
                tc((a, t) => t.FuzzyContains(a.Title), title)
            };

            return scoringFunctions;
        }

        private List<WorkVersion> FindByStringInexact(List<WorkVersion> workVersions, Func<WorkVersion, string, double> scoreFunction, string title)
        {
            const double fuzzThreshold = 0.7;
            const double fuzzGap = 0.4;

            var sortedWorkVersions = workVersions.Select(s => new
                {
                    MatchProb = scoreFunction(s, title),
                    Edition = s
                })
                .ToList()
                .OrderByDescending(s => s.MatchProb)
                .ToList();

            return sortedWorkVersions.TakeWhile((x, i) => i == 0 || sortedWorkVersions[i - 1].MatchProb - x.MatchProb < fuzzGap)
                .TakeWhile((x, i) => x.MatchProb > fuzzThreshold || (i > 0 && sortedWorkVersions[i - 1].MatchProb > fuzzThreshold))
                .Select(x => x.Edition)
                .ToList();
        }
    }
}
