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
        List<Work> GetWorksByAuthor(int authorId);
        List<Work> GetLinkedWorks(int authorId);
        List<int> GetLinkedAuthorIds(int workId);
        Dictionary<int, Work> GetNextWorksByAuthorMetadataId(IEnumerable<int> authorMetadataIds);
        Dictionary<int, Work> GetLastWorksByAuthorMetadataId(IEnumerable<int> authorMetadataIds);
        List<Work> GetWorksByAuthorMetadataId(int authorMetadataId);
        List<Work> GetWorksForRefresh(int authorMetadataId, List<string> foreignIds);
        List<Work> GetWorksByFileIds(IEnumerable<int> fileIds);
        Work AddWork(Work newWork, bool doRefresh = true);
        Work FindById(string foreignId);
        Work FindBySlug(string titleSlug);
        Work FindByTitle(int authorMetadataId, string title);
        Work FindByTitleInexact(int authorMetadataId, string title);
        List<Work> GetCandidates(int authorMetadataId, string title);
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
        List<Work> AuthorWorksBetweenDates(Author author, DateTime start, DateTime end, bool includeUnmonitored);
        void InsertMany(List<Work> works);
        void UpdateMany(List<Work> works);
        void DeleteMany(List<Work> works);
        void SetAddOptions(IEnumerable<Work> works);
        List<Work> GetAuthorWorksWithFiles(Author author);
        List<Work> GetLinkedWorksWithFiles(int authorId);
        List<int> WithMonitoredAuthor(IEnumerable<int> workIds);
        void LoadWorkAuthors(List<Work> works);
        void SetAuthor(List<Work> works, Author author);
    }

    public class WorkService : IWorkService,
                                IHandle<AuthorDeletedEvent>
    {
        private readonly IWorkRepository _workRepository;
        private readonly IEditionService _editionService;
        private readonly IWorkAuthorRepository _workAuthorRepository;
        private readonly ICitekeyService _citekeyService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public WorkService(IWorkRepository workRepository,
                           IEditionService editionService,
                           IWorkAuthorRepository workAuthorRepository,
                           ICitekeyService citekeyService,
                           IEventAggregator eventAggregator,
                           Logger logger)
        {
            _workRepository = workRepository;
            _editionService = editionService;
            _workAuthorRepository = workAuthorRepository;
            _citekeyService = citekeyService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public Work AddWork(Work newWork, bool doRefresh = true)
        {
            if (newWork.AuthorMetadataId == 0)
            {
                throw new InvalidOperationException("Cannot insert book with AuthorMetadataId = 0");
            }

            _citekeyService.SaveWithKeys(new List<Work> { newWork }, () => _workRepository.Upsert(newWork));
            _workAuthorRepository.Save(new List<Work> { newWork });

            var editions = newWork.Editions.Value;
            editions.ForEach(x => x.BookId = newWork.Id);

            _editionService.InsertMany(editions.Where(x => x.Id == 0).ToList());
            _editionService.SetMonitored(editions.FirstOrDefault(x => x.Monitored) ?? editions.First());

            _eventAggregator.PublishEvent(new WorkAddedEvent(GetWork(newWork.Id), doRefresh));

            return newWork;
        }

        public void DeleteWork(int workId, bool deleteFiles, bool addImportListExclusion = false)
        {
            var work = _workRepository.Get(workId);
            work.Author.LazyLoad();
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

        public Work FindByTitle(int authorMetadataId, string title)
        {
            return _workRepository.FindByTitle(authorMetadataId, title);
        }

        private List<Tuple<Func<Work, string, double>, string>> WorkScoringFunctions(string title, string cleanTitle)
        {
            Func<Func<Work, string, double>, string, Tuple<Func<Work, string, double>, string>> tc = Tuple.Create;
            var scoringFunctions = new List<Tuple<Func<Work, string, double>, string>>
            {
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), cleanTitle),
                tc((a, t) => a.Title.FuzzyMatch(t), title),
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), title.RemoveBracketsAndContents().CleanAuthorName()),
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), title.RemoveAfterDash().CleanAuthorName()),
                tc((a, t) => a.CleanTitle.FuzzyMatch(t), title.RemoveBracketsAndContents().RemoveAfterDash().CleanAuthorName()),
                tc((a, t) => t.FuzzyContains(a.CleanTitle), cleanTitle),
                tc((a, t) => t.FuzzyContains(a.Title), title),
                tc((a, t) => a.Title.SplitWorkTitle(a.AuthorMetadata.Value.Name).Item1.FuzzyMatch(t), title)
            };

            return scoringFunctions;
        }

        public Work FindByTitleInexact(int authorMetadataId, string title)
        {
            var works = GetWorksByAuthorMetadataId(authorMetadataId);

            foreach (var func in WorkScoringFunctions(title, title.CleanAuthorName()))
            {
                var results = FindByStringInexact(works, func.Item1, func.Item2);
                if (results.Count == 1)
                {
                    return results[0];
                }
            }

            return null;
        }

        public List<Work> GetCandidates(int authorMetadataId, string title)
        {
            var works = GetWorksByAuthorMetadataId(authorMetadataId);
            var output = new List<Work>();

            foreach (var func in WorkScoringFunctions(title, title.CleanAuthorName()))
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

        public List<Work> GetWorksByAuthor(int authorId)
        {
            return _workRepository.GetWorks(authorId).ToList();
        }

        // With the works they share with their home researcher (#90)
        public List<Work> GetLinkedWorks(int authorId)
        {
            return _workRepository.GetLinkedWorks(authorId);
        }

        // The library researchers among a work's authors
        public List<int> GetLinkedAuthorIds(int workId)
        {
            return _workAuthorRepository.GetByWorks(new List<int> { workId })
                .Where(w => w.AuthorId > 0)
                .Select(w => w.AuthorId.Value)
                .Distinct()
                .ToList();
        }

        public Dictionary<int, Work> GetNextWorksByAuthorMetadataId(IEnumerable<int> authorMetadataIds)
        {
            return _workRepository.GetNextWorks(authorMetadataIds);
        }

        public Dictionary<int, Work> GetLastWorksByAuthorMetadataId(IEnumerable<int> authorMetadataIds)
        {
            return _workRepository.GetLastWorks(authorMetadataIds);
        }

        public List<Work> GetWorksByAuthorMetadataId(int authorMetadataId)
        {
            return _workRepository.GetWorksByAuthorMetadataId(authorMetadataId).ToList();
        }

        public List<Work> GetWorksForRefresh(int authorMetadataId, List<string> foreignIds)
        {
            return _workRepository.GetWorksForRefresh(authorMetadataId, foreignIds);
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

        public List<Work> AuthorWorksBetweenDates(Author author, DateTime start, DateTime end, bool includeUnmonitored)
        {
            var works = _workRepository.AuthorWorksBetweenDates(author, start.ToUniversalTime(), end.ToUniversalTime(), includeUnmonitored);

            return works;
        }

        public List<Work> GetAuthorWorksWithFiles(Author author)
        {
            return _workRepository.GetAuthorWorksWithFiles(author);
        }

        public List<Work> GetLinkedWorksWithFiles(int authorId)
        {
            return _workRepository.GetLinkedWorksWithFiles(authorId);
        }

        // Which of these works have a monitored library researcher, home or co-author (#92)
        public List<int> WithMonitoredAuthor(IEnumerable<int> workIds)
        {
            return _workRepository.WithMonitoredAuthor(workIds);
        }

        // Loads the authors of many works at once, instead of one query per work
        public void LoadWorkAuthors(List<Work> works)
        {
            var authors = _workAuthorRepository.GetByWorks(works.Select(b => b.Id).ToList()).ToLookup(w => w.BookId);

            works.ForEach(b => b.WorkAuthors = authors[b.Id].ToList());
        }

        // Files the works under another home researcher; their authors are saved too when loaded
        public void SetAuthor(List<Work> works, Author author)
        {
            works.ForEach(b => b.AuthorMetadataId = author.AuthorMetadataId);

            _workRepository.SetFields(works, b => b.AuthorMetadataId, b => b.WorkAuthorsTruncated);
            _workAuthorRepository.Save(works);
        }

        public void InsertMany(List<Work> works)
        {
            if (works.Any(x => x.AuthorMetadataId == 0))
            {
                throw new InvalidOperationException("Cannot insert book with AuthorMetadataId = 0");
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
            _workRepository.DeleteMany(works);

            foreach (var work in works)
            {
                _eventAggregator.PublishEvent(new WorkDeletedEvent(work, false, false));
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

            // publish book edited event so author stats update
            _eventAggregator.PublishEvent(new WorkEditedEvent(work, work));

            _logger.Debug("Monitored flag for Book:{0} was set to {1}", workId, monitored);
        }

        public void SetMonitored(IEnumerable<int> ids, bool monitored)
        {
            _workRepository.SetMonitored(ids, monitored);

            // publish book edited event so author stats update
            foreach (var work in _workRepository.Get(ids))
            {
                _eventAggregator.PublishEvent(new WorkEditedEvent(work, work));
            }
        }

        public void UpdateLastSearchTime(List<Work> works)
        {
            _workRepository.SetFields(works, b => b.LastSearchTime);
        }

        public void Handle(AuthorDeletedEvent message)
        {
            var works = GetWorksByAuthorMetadataId(message.Author.AuthorMetadataId);
            DeleteMany(works);
        }
    }
}
