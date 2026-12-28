using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Datastore;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Books
{
    public interface IWorkService
    {
        Work GetWork(int workId);
        List<Work> GetWorks(IEnumerable<int> workIds);
        List<Work> GetWorksByResearcher(int researcherId);
        List<Work> GetLinkedWorks(int researcherId);
        List<int> GetLinkedResearcherIds(int workId);
        Dictionary<int, Work> GetNextWorksByResearcherMetadataId(IEnumerable<int> researcherMetadataIds);
        Dictionary<int, Work> GetLastWorksByResearcherMetadataId(IEnumerable<int> researcherMetadataIds);
        List<Work> GetWorksByResearcherMetadataId(int researcherMetadataId);
        List<Work> GetWorksForRefresh(int researcherMetadataId, List<string> foreignIds);
        List<Work> GetWorksByFileIds(IEnumerable<int> fileIds);
        Work AddWork(Work newWork, bool doRefresh = true);
        Work FindById(string foreignId);
        Work FindBySlug(string titleSlug);
        List<Work> FindByDoiOrArxivId(string doi, string arxivId);
        Dictionary<int, string> GetTitles();
        Work FindByTitle(int researcherMetadataId, string title);
        Work FindByTitleInexact(int researcherMetadataId, string title);
        List<Work> GetCandidates(int researcherMetadataId, string title);
        void DeleteWork(int workId, bool deleteFiles, bool addImportListExclusion = false);
        List<Work> GetAllWorks();
        Work UpdateWork(Work work);
        void SetWorkMonitored(int workId, bool monitored);
        void SetMonitored(IEnumerable<int> ids, bool monitored);
        void SetFigure(int workId, int? figure);
        void UpdateLastSearchTime(List<Work> works);
        PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec);
        List<Work> WorksBetweenDates(DateTime start, DateTime end, bool includeUnmonitored);
        List<Work> WorksFoundBetweenDates(DateTime start, DateTime end, bool includeUnmonitored);
        List<Work> WorksWithArxivVersionBetweenDates(DateTime start, DateTime end, bool includeUnmonitored);
        List<Work> ResearcherWorksBetweenDates(Researcher researcher, DateTime start, DateTime end, bool includeUnmonitored);
        void InsertMany(List<Work> works);
        void UpdateMany(List<Work> works);
        void DeleteMany(List<Work> works);
        void SetAddOptions(IEnumerable<Work> works);
        List<Work> GetResearcherWorksWithFiles(Researcher researcher);
        List<Work> GetLinkedWorksWithFiles(int researcherId);
        List<int> WithMonitoredResearcher(IEnumerable<int> workIds);
        void LoadWorkAuthors(List<Work> works);
        void SetResearcher(List<Work> works, Researcher researcher);
    }

    public class WorkService : IWorkService,
                                IHandle<ResearcherDeletedEvent>
    {
        private readonly IWorkRepository _workRepository;
        private readonly IWorkVersionService _workVersionService;
        private readonly IWorkAuthorRepository _workAuthorRepository;
        private readonly ICitekeyService _citekeyService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public WorkService(IWorkRepository workRepository,
                           IWorkVersionService workVersionService,
                           IWorkAuthorRepository workAuthorRepository,
                           ICitekeyService citekeyService,
                           IEventAggregator eventAggregator,
                           Logger logger)
        {
            _workRepository = workRepository;
            _workVersionService = workVersionService;
            _workAuthorRepository = workAuthorRepository;
            _citekeyService = citekeyService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public Work AddWork(Work newWork, bool doRefresh = true)
        {
            if (newWork.ResearcherMetadataId == 0)
            {
                throw new InvalidOperationException("Cannot insert work with ResearcherMetadataId = 0");
            }

            _citekeyService.SaveWithKeys(new List<Work> { newWork }, () => _workRepository.Upsert(newWork));
            _workAuthorRepository.Save(new List<Work> { newWork });

            var workVersions = newWork.Versions.Value;
            workVersions.ForEach(x => x.WorkId = newWork.Id);

            _workVersionService.InsertMany(workVersions.Where(x => x.Id == 0).ToList());
            _workVersionService.SetMonitored(workVersions.FirstOrDefault(x => x.Monitored) ?? workVersions.First());

            _eventAggregator.PublishEvent(new WorkAddedEvent(GetWork(newWork.Id), doRefresh));

            return newWork;
        }

        public void DeleteWork(int workId, bool deleteFiles, bool addImportListExclusion = false)
        {
            var work = _workRepository.Get(workId);
            work.Researcher.LazyLoad();

            // They can't be found once the work is gone (#142)
            work.WorkFiles?.LazyLoad();
            _workRepository.Delete(workId);
            _eventAggregator.PublishEvent(new WorkDeletedEvent(work, deleteFiles, addImportListExclusion));
        }

        public Work FindById(string foreignId)
        {
            return _workRepository.FindById(foreignId);
        }

        public Work FindBySlug(string titleSlug)
        {
            return _workRepository.FindBySlug(titleSlug);
        }

        public List<Work> FindByDoiOrArxivId(string doi, string arxivId)
        {
            return _workRepository.FindByDoiOrArxivId(doi, arxivId);
        }

        public Dictionary<int, string> GetTitles()
        {
            return _workRepository.GetTitles();
        }

        public Work FindByTitle(int researcherMetadataId, string title)
        {
            return _workRepository.FindByTitle(researcherMetadataId, title);
        }

        private List<Tuple<Func<Work, string, double>, string>> WorkScoringFunctions(string title, string cleanTitle)
        {
            Func<Func<Work, string, double>, string, Tuple<Func<Work, string, double>, string>> tc = Tuple.Create;
            var scoringFunctions = new List<Tuple<Func<Work, string, double>, string>>
            {
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), cleanTitle),
                tc((a, t) => a.Title.FuzzyMatch(t), title),
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), title.RemoveBracketsAndContents().CleanResearcherName()),
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), title.RemoveAfterDash().CleanResearcherName()),
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), title.RemoveBracketsAndContents().RemoveAfterDash().CleanResearcherName()),
                tc((a, t) => t.FuzzyContains(a.CleanTitle), cleanTitle),
                tc((a, t) => t.FuzzyContains(a.Title), title),
                tc((a, t) => a.Title.SplitWorkTitle(a.ResearcherMetadata.Value.Name).Item1.FuzzyMatch(t), title)
            };

            return scoringFunctions;
        }

        public Work FindByTitleInexact(int researcherMetadataId, string title)
        {
            var works = GetWorksByResearcherMetadataId(researcherMetadataId);

            foreach (var func in WorkScoringFunctions(title, title.CleanResearcherName()))
            {
                var results = FindByStringInexact(works, func.Item1, func.Item2);
                if (results.Count == 1)
                {
                    return results[0];
                }
            }

            return null;
        }

        public List<Work> GetCandidates(int researcherMetadataId, string title)
        {
            var works = GetWorksByResearcherMetadataId(researcherMetadataId);
            var output = new List<Work>();

            foreach (var func in WorkScoringFunctions(title, title.CleanResearcherName()))
            {
                output.AddRange(FindByStringInexact(works, func.Item1, func.Item2));
            }

            return output.DistinctBy(x => x.Id).ToList();
        }

        private List<Work> FindByStringInexact(List<Work> works, Func<Work, string, double> scoreFunction, string title)
        {
            const double fuzzThreshold = 0.7;
            const double fuzzGap = 0.4;

            var sortedWorks = works.Select(s => new
            {
                MatchProb = scoreFunction(s, title),
                Book = s
            })
                .ToList()
                .OrderByDescending(s => s.MatchProb)
                .ToList();

            return sortedWorks.TakeWhile((x, i) => i == 0 || sortedWorks[i - 1].MatchProb - x.MatchProb < fuzzGap)
                .TakeWhile((x, i) => x.MatchProb > fuzzThreshold || (i > 0 && sortedWorks[i - 1].MatchProb > fuzzThreshold))
                .Select(x => x.Book)
                .ToList();
        }

        public List<Work> GetAllWorks()
        {
            return _workRepository.All().ToList();
        }

        public Work GetWork(int workId)
        {
            return _workRepository.Get(workId);
        }

        public List<Work> GetWorks(IEnumerable<int> workIds)
        {
            return _workRepository.Get(workIds).ToList();
        }

        public List<Work> GetWorksByResearcher(int researcherId)
        {
            return _workRepository.GetWorks(researcherId).ToList();
        }

        // With the works they share with their home researcher (#90)
        public List<Work> GetLinkedWorks(int researcherId)
        {
            return _workRepository.GetLinkedWorks(researcherId);
        }

        // The library researchers among a work's authors
        public List<int> GetLinkedResearcherIds(int workId)
        {
            return _workAuthorRepository.GetByWorks(new List<int> { workId })
                .Where(w => w.ResearcherId > 0)
                .Select(w => w.ResearcherId.Value)
                .Distinct()
                .ToList();
        }

        public Dictionary<int, Work> GetNextWorksByResearcherMetadataId(IEnumerable<int> researcherMetadataIds)
        {
            return _workRepository.GetNextWorks(researcherMetadataIds);
        }

        public Dictionary<int, Work> GetLastWorksByResearcherMetadataId(IEnumerable<int> researcherMetadataIds)
        {
            return _workRepository.GetLastWorks(researcherMetadataIds);
        }

        public List<Work> GetWorksByResearcherMetadataId(int researcherMetadataId)
        {
            return _workRepository.GetWorksByResearcherMetadataId(researcherMetadataId).ToList();
        }

        public List<Work> GetWorksForRefresh(int researcherMetadataId, List<string> foreignIds)
        {
            return _workRepository.GetWorksForRefresh(researcherMetadataId, foreignIds);
        }

        public List<Work> GetWorksByFileIds(IEnumerable<int> fileIds)
        {
            return _workRepository.GetWorksByFileIds(fileIds);
        }

        public void SetAddOptions(IEnumerable<Work> works)
        {
            _workRepository.SetFields(works.ToList(), s => s.AddOptions);
        }

        public PagingSpec<Work> WorksWithoutFiles(PagingSpec<Work> pagingSpec)
        {
            var workResult = _workRepository.WorksWithoutFiles(pagingSpec);

            return workResult;
        }

        public List<Work> WorksBetweenDates(DateTime start, DateTime end, bool includeUnmonitored)
        {
            var works = _workRepository.WorksBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored);

            return works;
        }

        public List<Work> WorksFoundBetweenDates(DateTime start, DateTime end, bool includeUnmonitored)
        {
            return _workRepository.WorksFoundBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored);
        }

        public List<Work> WorksWithArxivVersionBetweenDates(DateTime start, DateTime end, bool includeUnmonitored)
        {
            return _workRepository.WorksWithArxivVersionBetweenDates(start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored);
        }

        public List<Work> ResearcherWorksBetweenDates(Researcher researcher, DateTime start, DateTime end, bool includeUnmonitored)
        {
            var works = _workRepository.ResearcherWorksBetweenDates(researcher, start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored);

            return works;
        }

        public List<Work> GetResearcherWorksWithFiles(Researcher researcher)
        {
            return _workRepository.GetResearcherWorksWithFiles(researcher);
        }

        public List<Work> GetLinkedWorksWithFiles(int researcherId)
        {
            return _workRepository.GetLinkedWorksWithFiles(researcherId);
        }

        // Which of these works have a monitored library researcher, home or co-author (#92)
        public List<int> WithMonitoredResearcher(IEnumerable<int> workIds)
        {
            return _workRepository.WithMonitoredResearcher(workIds);
        }

        // Loads the authors of many works at once, instead of one query per work
        public void LoadWorkAuthors(List<Work> works)
        {
            var authors = _workAuthorRepository.GetByWorks(works.Select(b => b.Id).ToList()).ToLookup(w => w.WorkId);

            works.ForEach(b => b.WorkAuthors = authors[b.Id].ToList());
        }

        // Files the works under another home researcher; their authors are saved too when loaded
        public void SetResearcher(List<Work> works, Researcher researcher)
        {
            works.ForEach(b => b.ResearcherMetadataId = researcher.ResearcherMetadataId);

            _workRepository.SetFields(works, b => b.ResearcherMetadataId, b => b.WorkAuthorsTruncated);
            _workAuthorRepository.Save(works);
        }

        public void InsertMany(List<Work> works)
        {
            if (works.Any(x => x.ResearcherMetadataId == 0))
            {
                throw new InvalidOperationException("Cannot insert work with ResearcherMetadataId = 0");
            }

            _citekeyService.SaveWithKeys(works, () => _workRepository.InsertMany(works));
            _workAuthorRepository.Save(works);
        }

        public void UpdateMany(List<Work> works)
        {
            _citekeyService.SaveWithKeys(works, () => _workRepository.UpdateMany(works));
            _workAuthorRepository.Save(works);
        }

        public void DeleteMany(List<Work> works)
        {
            DeleteMany(works, false);
        }

        private void DeleteMany(List<Work> works, bool withResearcher)
        {
            _workRepository.DeleteMany(works);

            foreach (var work in works)
            {
                _eventAggregator.PublishEvent(new WorkDeletedEvent(work, false, false, withResearcher));
            }
        }

        public Work UpdateWork(Work work)
        {
            var storedWork = GetWork(work.Id);
            _citekeyService.SaveWithKeys(new List<Work> { work }, () => _workRepository.Update(work));

            _eventAggregator.PublishEvent(new WorkEditedEvent(work, storedWork));

            return work;
        }

        public void SetFigure(int workId, int? figure)
        {
            _workRepository.SetFields(new Work { Id = workId, Figure = figure }, b => b.Figure);
        }

        public void SetWorkMonitored(int workId, bool monitored)
        {
            var work = _workRepository.Get(workId);
            _workRepository.SetMonitoredFlat(work, monitored);

            // publish work edited event so researcher stats update
            _eventAggregator.PublishEvent(new WorkEditedEvent(work, work));

            _logger.Debug("Monitored flag for Work:{0} was set to {1}", workId, monitored);
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            _workRepository.SetMonitored(ids, monitored);

            // publish work edited event so researcher stats update
            foreach (var work in _workRepository.Get(ids))
            {
                _eventAggregator.PublishEvent(new WorkEditedEvent(work, work));
            }
        }

        public void UpdateLastSearchTime(List<Work> works)
        {
            _workRepository.SetFields(works, b => b.LastSearchTime);
        }

        public void Handle(ResearcherDeletedEvent message)
        {
            var works = GetWorksByResearcherMetadataId(message.Researcher.ResearcherMetadataId);
            DeleteMany(works, true);
        }
    }
}
