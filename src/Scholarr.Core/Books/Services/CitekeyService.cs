using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Lifecycle;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.Books
{
    public interface ICitekeyService
    {
        void SaveWithKeys(List<Work> works, Action save);
    }

    // Gives each work its citation key once its authors are known, and never changes it after that:
    // people cite from these keys, so a corrected title or a deleted work must not move them (#89)
    public class CitekeyService : ICitekeyService, IHandle<ApplicationStartedEvent>
    {
        // Keys are chosen and saved together, so two refreshes can't pick the same one
        private readonly object _lock = new ();

        private readonly IWorkRepository _workRepository;
        private readonly IWorkAuthorRepository _workAuthorRepository;
        private readonly Logger _logger;

        public CitekeyService(IWorkRepository workRepository, IWorkAuthorRepository workAuthorRepository, Logger logger)
        {
            _workRepository = workRepository;
            _workAuthorRepository = workAuthorRepository;
            _logger = logger;
        }

        public void SaveWithKeys(List<Work> works, Action save)
        {
            if (works.All(b => b.Citekey != null))
            {
                save();
                return;
            }

            lock (_lock)
            {
                AssignKeys(works);
                save();
            }
        }

        // Works from before #89, in the order they were added
        public void Handle(ApplicationStartedEvent message)
        {
            lock (_lock)
            {
                var works = _workRepository.All().Where(b => b.Citekey == null).OrderBy(b => b.Id).ToList();

                if (!works.Any())
                {
                    return;
                }

                var authors = _workAuthorRepository.GetByWorks(works.Select(b => b.Id).ToList()).ToLookup(a => a.BookId);
                works.ForEach(b => b.WorkAuthors = authors[b.Id].ToList());
                AssignKeys(works);

                var assigned = works.Where(b => b.Citekey != null).ToList();
                _workRepository.SetFields(assigned, b => b.Citekey);
                _logger.Debug("Gave {0} works a citekey", assigned.Count);
            }
        }

        private void AssignKeys(List<Work> works)
        {
            var stored = _workRepository.GetCitekeys();
            var taken = stored.Values.Concat(works.Select(b => b.Citekey).Where(k => k != null)).ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var work in works.Where(b => b.Citekey == null))
            {
                // A copy read before the key was given must not clear it
                if (stored.TryGetValue(work.Id, out var key))
                {
                    work.Citekey = key;
                    continue;
                }

                var first = work.WorkAuthors?.Value?.FirstOrDefault();

                if (first == null)
                {
                    continue;
                }

                key = Citekey.For(WorkFields.LastName(first.Name), work.Title, work.ReleaseDate?.Year);
                work.Citekey = Citekey.Unique(key.IsNullOrWhiteSpace() ? work.ForeignBookId : key, taken);
                taken.Add(work.Citekey);
            }
        }
    }
}
