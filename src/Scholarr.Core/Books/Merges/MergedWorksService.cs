using System;
using System.Collections.Generic;
using System.Linq;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Books
{
    public interface IMergedWorks
    {
        // Makes works just fetched from OpenAlex look like the library: a merged preprint is left
        // out and its copies are added to its published paper. A preprint missing from the list is
        // fetched, so a refresh doesn't lose its copies.
        void Apply(List<Work> fetched, Func<string, Work> fetch);

        // The library's published paper that this preprint was merged into, or null
        Work PublishedWork(string foreignWorkId);

        // The preprints merged into each of these works
        ILookup<string, WorkMerge> Preprints(IEnumerable<string> foreignWorkIds);
    }

    public class MergedWorksService : IMergedWorks
    {
        private readonly IWorkMergeRepository _repository;
        private readonly IWorkService _workService;

        public MergedWorksService(IWorkMergeRepository repository, IWorkService workService)
        {
            _repository = repository;
            _workService = workService;
        }

        public void Apply(List<Work> fetched, Func<string, Work> fetch)
        {
            foreach (var merge in _repository.FindFor(fetched.Select(b => b.ForeignBookId)))
            {
                var preprint = fetched.FirstOrDefault(b => b.ForeignBookId == merge.ForeignBookId);
                var published = fetched.FirstOrDefault(b => b.ForeignBookId == merge.MergedInto);

                if (published == null)
                {
                    // Once OpenAlex and the library no longer have the paper, the preprint is a work again
                    if (_workService.FindById(merge.MergedInto) != null)
                    {
                        fetched.Remove(preprint);
                    }

                    continue;
                }

                fetched.Remove(preprint);
                preprint ??= fetch(merge.ForeignBookId);

                // OpenAlex may have joined the two itself, and then answers with the paper
                if (preprint?.ForeignBookId == merge.ForeignBookId)
                {
                    AddCopies(published, preprint);
                }
            }
        }

        public Work PublishedWork(string foreignWorkId)
        {
            var merge = _repository.FindFor(new[] { foreignWorkId }).FirstOrDefault(m => m.ForeignBookId == foreignWorkId);

            return merge == null ? null : _workService.FindById(merge.MergedInto);
        }

        public ILookup<string, WorkMerge> Preprints(IEnumerable<string> foreignWorkIds)
        {
            return _repository.FindFor(foreignWorkIds).OrderBy(m => m.ReleaseDate).ToLookup(m => m.MergedInto);
        }

        public static bool IsArxivCopy(WorkVersion copy, string arxivId)
        {
            return ArxivPart(copy) == ":arxiv:" + arxivId;
        }

        // The copy of the paper that is the same as this copy of the preprint, or null. Copies keep
        // their keys, so the arXiv copy is known by the end of its key ("W1:arxiv:2511.02864").
        public static WorkVersion SameCopy(WorkVersion copy, IEnumerable<WorkVersion> copies)
        {
            var arxiv = ArxivPart(copy);
            var urls = copy.Links.Select(l => l.Url).ToHashSet(StringComparer.OrdinalIgnoreCase);

            return copies.FirstOrDefault(c => (arxiv != null && ArxivPart(c) == arxiv) || c.Links.Any(l => urls.Contains(l.Url)));
        }

        private static void AddCopies(Work published, Work preprint)
        {
            published.ArxivId = published.ArxivId.IsNotNullOrWhiteSpace() ? published.ArxivId : preprint.ArxivId;

            var copies = published.Editions.Value;

            foreach (var copy in preprint.Editions.Value.Where(c => SameCopy(c, copies) == null).ToList())
            {
                copy.Monitored = false;
                copies.Add(copy);
            }
        }

        private static string ArxivPart(WorkVersion copy)
        {
            var start = copy.ForeignEditionId?.IndexOf(":arxiv:", StringComparison.Ordinal) ?? -1;

            return start < 0 ? null : copy.ForeignEditionId.Substring(start);
        }
    }
}
