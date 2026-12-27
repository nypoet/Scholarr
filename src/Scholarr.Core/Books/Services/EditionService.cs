using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Books
{
    public interface IEditionService
    {
        Edition GetEdition(int id);
        Edition GetEditionByForeignEditionId(string foreignEditionId);
        List<Edition> GetAllMonitoredEditions();
        void InsertMany(List<Edition> editions);
        void UpdateMany(List<Edition> editions);
        void DeleteMany(List<Edition> editions);
        List<Edition> GetEditionsForRefresh(int workId, List<string> foreignEditionIds);
        List<Edition> GetEditionsByWork(int workId);
        List<Edition> GetEditionsByWork(IEnumerable<int> workIds);
        List<Edition> GetEditionsByResearcher(int researcherId);
        Edition FindByTitle(int researcherMetadataId, string title);
        Edition FindByTitleInexact(int researcherMetadataId, string title);
        List<Edition> GetCandidates(int researcherMetadataId, string title);
        List<Edition> SetMonitored(Edition edition);
    }

    public class EditionService : IEditionService,
        IHandle<WorkDeletedEvent>
    {
        private readonly IEditionRepository _editionRepository;
        private readonly IEventAggregator _eventAggregator;

        public EditionService(IEditionRepository editionRepository,
                              IEventAggregator eventAggregator)
        {
            _editionRepository = editionRepository;
            _eventAggregator = eventAggregator;
        }

        public Edition GetEdition(int id)
        {
            return _editionRepository.Get(id);
        }

        public Edition GetEditionByForeignEditionId(string foreignEditionId)
        {
            return _editionRepository.FindByForeignEditionId(foreignEditionId);
        }

        public List<Edition> GetAllMonitoredEditions()
        {
            return _editionRepository.GetAllMonitoredEditions();
        }

        public void InsertMany(List<Edition> editions)
        {
            _editionRepository.InsertMany(editions);
        }

        public void UpdateMany(List<Edition> editions)
        {
            _editionRepository.UpdateMany(editions);
        }

        public void DeleteMany(List<Edition> editions)
        {
            _editionRepository.DeleteMany(editions);
            foreach (var edition in editions)
            {
                _eventAggregator.PublishEvent(new EditionDeletedEvent(edition));
            }
        }

        public List<Edition> GetEditionsForRefresh(int workId, List<string> foreignEditionIds)
        {
            return _editionRepository.GetEditionsForRefresh(workId, foreignEditionIds);
        }

        public List<Edition> GetEditionsByWork(int workId)
        {
            return _editionRepository.FindByWork(new[] { workId });
        }

        public List<Edition> GetEditionsByWork(IEnumerable<int> workIds)
        {
            return _editionRepository.FindByWork(workIds);
        }

        public List<Edition> GetEditionsByResearcher(int researcherId)
        {
            return _editionRepository.FindByResearcher(researcherId);
        }

        public Edition FindByTitle(int researcherMetadataId, string title)
        {
            return _editionRepository.FindByTitle(researcherMetadataId, title);
        }

        public Edition FindByTitleInexact(int researcherMetadataId, string title)
        {
            var works = _editionRepository.FindByResearcherMetadataId(researcherMetadataId, true);

            foreach (var func in EditionScoringFunctions(title))
            {
                var results = FindByStringInexact(works, func.Item1, func.Item2);
                if (results.Count == 1)
                {
                    return results[0];
                }
            }

            return null;
        }

        public List<Edition> GetCandidates(int researcherMetadataId, string title)
        {
            var works = _editionRepository.FindByResearcherMetadataId(researcherMetadataId, true);
            var output = new List<Edition>();

            foreach (var func in EditionScoringFunctions(title))
            {
                output.AddRange(FindByStringInexact(works, func.Item1, func.Item2));
            }

            return output.DistinctBy(x => x.Id).ToList();
        }

        public List<Edition> SetMonitored(Edition edition)
        {
            return _editionRepository.SetMonitored(edition);
        }

        public void Handle(WorkDeletedEvent message)
        {
            var editions = GetEditionsByWork(message.Work.Id);
            DeleteMany(editions);
        }

        private List<Tuple<Func<Edition, string, double>, string>> EditionScoringFunctions(string title)
        {
            Func<Func<Edition, string, double>, string, Tuple<Func<Edition, string, double>, string>> tc = Tuple.Create;
            var scoringFunctions = new List<Tuple<Func<Edition, string, double>, string>>
            {
                tc((a, t) => a.Title.FuzzyMatch(t), title),
                tc((a, t) => a.Title.FuzzyMatch(t), title.RemoveBracketsAndContents().CleanResearcherName()),
                tc((a, t) => a.Title.FuzzyMatch(t), title.RemoveAfterDash().CleanResearcherName()),
                tc((a, t) => a.Title.FuzzyMatch(t), title.RemoveBracketsAndContents().RemoveAfterDash().CleanResearcherName()),
                tc((a, t) => t.FuzzyContains(a.Title), title)
            };

            return scoringFunctions;
        }

        private List<Edition> FindByStringInexact(List<Edition> editions, Func<Edition, string, double> scoreFunction, string title)
        {
            const double fuzzThreshold = 0.7;
            const double fuzzGap = 0.4;

            var sortedEditions = editions.Select(s => new
                {
                    MatchProb = scoreFunction(s, title),
                    Edition = s
                })
                .ToList()
                .OrderByDescending(s => s.MatchProb)
                .ToList();

            return sortedEditions.TakeWhile((x, i) => i == 0 || sortedEditions[i - 1].MatchProb - x.MatchProb < fuzzGap)
                .TakeWhile((x, i) => x.MatchProb > fuzzThreshold || (i > 0 && sortedEditions[i - 1].MatchProb > fuzzThreshold))
                .Select(x => x.Edition)
                .ToList();
        }
    }
}
