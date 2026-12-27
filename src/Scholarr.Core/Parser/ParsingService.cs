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
        Author GetAuthor(string title);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, SearchCriteriaBase searchCriteria = null);
        RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int authorId, IEnumerable<int> workIds);
        List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Author author, SearchCriteriaBase searchCriteria = null);

        ParsedWorkInfo ParseWorkTitleFuzzy(string title);

        // Music stuff here
        Work GetLocalWork(string filename, Author author);
    }

    public class ParsingService : IParsingService
    {
        private readonly IAuthorService _authorService;
        private readonly IWorkService _workService;
        private readonly IEditionService _editionService;
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public ParsingService(IAuthorService authorService,
                              IWorkService workService,
                              IEditionService editionService,
                              IMediaFileService mediaFileService,
                              Logger logger)
        {
            _workService = workService;
            _editionService = editionService;
            _authorService = authorService;
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public Author GetAuthor(string title)
        {
            var parsedWorkInfo = Parser.ParseWorkTitle(title);

            if (parsedWorkInfo != null && !parsedWorkInfo.AuthorName.IsNullOrWhiteSpace())
            {
                title = parsedWorkInfo.AuthorName;
            }

            var authorInfo = _authorService.FindByName(title);

            if (authorInfo == null)
            {
                _logger.Debug("Trying inexact author match for {0}", title);
                authorInfo = _authorService.FindByNameInexact(title);
            }

            return authorInfo;
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, SearchCriteriaBase searchCriteria = null)
        {
            var remoteWork = new RemoteWork
            {
                ParsedBookInfo = parsedWorkInfo,
            };

            var known = FindKnownWork(parsedWorkInfo, searchCriteria);

            if (known != null)
            {
                remoteWork.Author = searchCriteria?.Author?.AuthorMetadataId == known.AuthorMetadataId ?
                    searchCriteria.Author :
                    _authorService.GetAuthorByMetadataId(known.AuthorMetadataId);
                remoteWork.Books = new List<Work> { known };

                return remoteWork;
            }

            var author = GetAuthor(parsedWorkInfo, searchCriteria);

            if (author == null)
            {
                return remoteWork;
            }

            remoteWork.Author = author;
            remoteWork.Books = GetWorks(parsedWorkInfo, author, searchCriteria);

            return remoteWork;
        }

        public List<Work> GetWorks(ParsedWorkInfo parsedWorkInfo, Author author, SearchCriteriaBase searchCriteria = null)
        {
            var workTitle = parsedWorkInfo.BookTitle;
            var result = new List<Work>();

            if (parsedWorkInfo.BookTitle == null)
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
                    return _workService.AuthorWorksBetweenDates(author,
                        new DateTime(parsedWorkInfo.DiscographyStart, 1, 1),
                        new DateTime(parsedWorkInfo.DiscographyEnd, 12, 31),
                        false);
                }

                if (parsedWorkInfo.DiscographyEnd > 0)
                {
                    return _workService.AuthorWorksBetweenDates(author,
                        new DateTime(1800, 1, 1),
                        new DateTime(parsedWorkInfo.DiscographyEnd, 12, 31),
                        false);
                }

                return _workService.GetWorksByAuthor(author.Id);
            }

            if (searchCriteria != null)
            {
                var cleanTitle = Parser.CleanAuthorName(parsedWorkInfo.BookTitle);
                workInfo = searchCriteria.Books.ExclusiveOrDefault(e => e.Title == workTitle || e.CleanTitle == cleanTitle);
            }

            if (workInfo == null)
            {
                // TODO: Search by Title and Year instead of just Title when matching
                workInfo = _workService.FindByTitle(author.AuthorMetadataId, parsedWorkInfo.BookTitle);
            }

            if (workInfo == null)
            {
                var edition = _editionService.FindByTitle(author.AuthorMetadataId, parsedWorkInfo.BookTitle);
                workInfo = edition?.Work.Value;
            }

            if (workInfo == null)
            {
                _logger.Debug("Trying inexact book match for {0}", parsedWorkInfo.BookTitle);
                workInfo = _workService.FindByTitleInexact(author.AuthorMetadataId, parsedWorkInfo.BookTitle);
            }

            if (workInfo == null)
            {
                _logger.Debug("Trying inexact edition match for {0}", parsedWorkInfo.BookTitle);
                var edition = _editionService.FindByTitleInexact(author.AuthorMetadataId, parsedWorkInfo.BookTitle);
                workInfo = edition?.Work.Value;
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
            if (parsedWorkInfo.ForeignBookId.IsNullOrWhiteSpace())
            {
                return null;
            }

            return searchCriteria?.Books?.FirstOrDefault(b => b.ForeignBookId == parsedWorkInfo.ForeignBookId) ??
                   _workService.FindById(parsedWorkInfo.ForeignBookId);
        }

        public RemoteWork Map(ParsedWorkInfo parsedWorkInfo, int authorId, IEnumerable<int> workIds)
        {
            return new RemoteWork
            {
                ParsedBookInfo = parsedWorkInfo,
                Author = _authorService.GetAuthor(authorId),
                Books = _workService.GetWorks(workIds)
            };
        }

        private Author GetAuthor(ParsedWorkInfo parsedWorkInfo, SearchCriteriaBase searchCriteria)
        {
            Author author = null;

            if (searchCriteria != null)
            {
                if (searchCriteria.Author.CleanName == parsedWorkInfo.AuthorName.CleanAuthorName())
                {
                    return searchCriteria.Author;
                }
            }

            author = _authorService.FindByName(parsedWorkInfo.AuthorName);

            if (author == null)
            {
                _logger.Debug("Trying inexact author match for {0}", parsedWorkInfo.AuthorName);
                author = _authorService.FindByNameInexact(parsedWorkInfo.AuthorName);
            }

            if (author == null)
            {
                _logger.Debug("No matching author {0}", parsedWorkInfo.AuthorName);
                return null;
            }

            return author;
        }

        public ParsedWorkInfo ParseWorkTitleFuzzy(string title)
        {
            var bestScore = 0.0;

            Author bestAuthor = null;
            Work bestWork = null;

            var possibleAuthors = _authorService.GetReportCandidates(title);

            foreach (var author in possibleAuthors)
            {
                _logger.Trace($"Trying possible author {author}");

                var authorMatch = title.FuzzyMatch(author.Metadata.Value.Name, 0.5);
                var possibleWorks = _workService.GetCandidates(author.AuthorMetadataId, title);

                foreach (var work in possibleWorks)
                {
                    var workMatch = title.FuzzyMatch(work.Title, 0.5);
                    var score = (authorMatch.Item3 + workMatch.Item3) / 2;

                    _logger.Trace($"Book {work} has score {score}");

                    if (score > bestScore)
                    {
                        bestAuthor = author;
                        bestWork = work;
                    }
                }

                var possibleEditions = _editionService.GetCandidates(author.AuthorMetadataId, title);
                foreach (var edition in possibleEditions)
                {
                    var editionMatch = title.FuzzyMatch(edition.Title, 0.5);
                    var score = (authorMatch.Item3 + editionMatch.Item3) / 2;

                    _logger.Trace($"Edition {edition} has score {score}");

                    if (score > bestScore)
                    {
                        bestAuthor = author;
                        bestWork = edition.Work.Value;
                    }
                }
            }

            _logger.Trace($"Best match: {bestAuthor} {bestWork}");

            if (bestAuthor != null)
            {
                return Parser.ParseWorkTitleWithSearchCriteria(title, bestAuthor, new List<Work> { bestWork });
            }

            return null;
        }

        public Work GetLocalWork(string filename, Author author)
        {
            if (Path.HasExtension(filename))
            {
                filename = Path.GetDirectoryName(filename);
            }

            var tracksInWork = _mediaFileService.GetFilesByAuthor(author.Id)
                .FindAll(s => Path.GetDirectoryName(s.Path) == filename)
                .DistinctBy(s => s.EditionId)
                .ToList();

            return tracksInWork.Count == 1 ? _workService.GetWork(tracksInWork.First().EditionId) : null;
        }
    }
}
