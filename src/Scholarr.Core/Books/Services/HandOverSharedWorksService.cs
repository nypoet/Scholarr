using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books.Commands;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;
using Scholarr.Core.Messaging.Events;
using Scholarr.Core.MetadataSource;

namespace Scholarr.Core.Books
{
    public interface IHandOverSharedWorks
    {
        void HandOverUncredited(Researcher home, List<Work> credited);
        void MoveTo(int workId, int researcherId);
    }

    // When a shared work's home researcher goes, the work goes to the library researcher among its
    // other authors who was added first (#93). The user can also choose the home (#91).
    public class HandOverSharedWorksService : IHandOverSharedWorks,
                                              IHandle<ResearcherDeletingEvent>,
                                              IExecute<MoveWorksCommand>
    {
        private readonly IResearcherService _researcherService;
        private readonly IWorkService _workService;
        private readonly IProvideWorkInfo _workInfo;
        private readonly IMediaFileService _mediaFileService;
        private readonly IDeleteMediaFiles _mediaFileDeletionService;
        private readonly IRenameWorkFileService _renameWorkFileService;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        public HandOverSharedWorksService(IResearcherService researcherService,
                                          IWorkService workService,
                                          IProvideWorkInfo workInfo,
                                          IMediaFileService mediaFileService,
                                          IDeleteMediaFiles mediaFileDeletionService,
                                          IRenameWorkFileService renameWorkFileService,
                                          IEventAggregator eventAggregator,
                                          Logger logger)
        {
            _researcherService = researcherService;
            _workService = workService;
            _workInfo = workInfo;
            _mediaFileService = mediaFileService;
            _mediaFileDeletionService = mediaFileDeletionService;
            _renameWorkFileService = renameWorkFileService;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public void Handle(ResearcherDeletingEvent message)
        {
            var works = _workService.GetWorksByResearcher(message.Researcher.Id);
            _workService.LoadWorkAuthors(works);

            HandOver(message.Researcher, works, message.DeleteFiles);
        }

        // credited are the works the provider lists for the home researcher now. One that is missing
        // is looked up by itself, because it may be missing for another reason. A failed lookup
        // stops the refresh, so nothing is removed on a guess.
        public void HandOverUncredited(Researcher home, List<Work> credited)
        {
            var ids = credited.Select(b => b.ForeignWorkId).ToHashSet();
            var missing = _workService.GetWorksByResearcher(home.Id).Where(b => !ids.Contains(b.ForeignWorkId)).ToList();
            _workService.LoadWorkAuthors(missing);

            var uncredited = new List<Work>();

            foreach (var work in missing.Where(b => b.WorkAuthors.Value.Any(w => w.ResearcherId > 0 && w.ResearcherId != home.Id)))
            {
                try
                {
                    var current = _workInfo.GetWorkInfo(work.ForeignWorkId).Item2;

                    if (current.ForeignWorkId == work.ForeignWorkId &&
                        !current.WorkAuthorsTruncated &&
                        current.WorkAuthors.Value.All(w => w.ForeignResearcherId != home.ForeignResearcherId))
                    {
                        work.WorkAuthors = current.WorkAuthors;
                        work.WorkAuthorsTruncated = false;
                        uncredited.Add(work);
                    }
                }
                catch (WorkNotFoundException)
                {
                    _logger.Debug("{0} is no longer known to the provider", work);
                }
            }

            HandOver(home, uncredited, false);
        }

        // The user's choice, so all or nothing: when a file can't be moved the work goes back
        public void MoveTo(int workId, int researcherId)
        {
            var works = _workService.GetWorks(new[] { workId });
            var work = works.Single();
            var from = _researcherService.GetResearcherByMetadataId(work.ResearcherMetadataId);

            if (from.Id == researcherId)
            {
                return;
            }

            var to = _researcherService.GetResearcher(researcherId);
            _workService.LoadWorkAuthors(works);

            if (work.WorkAuthors.Value.All(w => w.ForeignResearcherId != to.ForeignResearcherId))
            {
                throw Refused($"{to.Name} is not an author of this work", researcherId);
            }

            _logger.Info("Moving {0} from {1} to {2}", work, from.Name, to.Name);

            var files = _mediaFileService.GetFilesByWork(workId);
            SetHome(from, to, works, files);

            var moved = files.Where(f => to.Path.IsParentPath(f.Path)).ToList();

            if (moved.Count < files.Count)
            {
                _logger.Warn("Moving {0} back to {1}, because not all of its files could be moved", work, from.Name);
                SetHome(to, from, works, moved);

                throw Refused($"The file could not be moved to {to.Path}, so nothing was changed. A file with the same name may already be there; the log has the reason.", researcherId);
            }
        }

        // Many works at once (#95). One that can't move stays where it is, and the rest carry on.
        public void Execute(MoveWorksCommand message)
        {
            var to = _researcherService.GetResearcher(message.ResearcherId);
            var works = _workService.GetWorks(message.WorkIds);
            var stayed = 0;

            for (var i = 0; i < works.Count; i++)
            {
                _logger.ProgressInfo("Moving work {0} of {1} to {2}", i + 1, works.Count, to.Name);

                try
                {
                    MoveTo(works[i].Id, to.Id);
                }
                catch (ValidationException ex)
                {
                    stayed++;
                    _logger.Warn("{0} stays where it is: {1}", works[i], string.Join("; ", ex.Errors.Select(e => e.ErrorMessage)));
                }
                catch (Exception ex)
                {
                    stayed++;
                    _logger.Error(ex, "Couldn't move {0} to {1}", works[i], to.Name);
                }
            }

            var moved = works.Count - stayed;
            var result = $"Moved {moved} {(moved == 1 ? "work" : "works")} to {to.Name}";

            _logger.ProgressInfo("{0}", stayed == 0 ? result : $"{result}; {stayed} stayed, see the log");
        }

        private static ValidationException Refused(string message, int researcherId)
        {
            return new ValidationException(new List<ValidationFailure> { new ValidationFailure("AuthorId", message, researcherId) });
        }

        private void HandOver(Researcher from, List<Work> works, bool deleteFiles)
        {
            if (!works.Any())
            {
                return;
            }

            var others = _researcherService.GetAllResearchers().Where(a => a.Id != from.Id).OrderBy(a => a.Added).ThenBy(a => a.Id).ToList();

            var groups = works
                .Select(b => (Work: b, To: others.FirstOrDefault(a => b.WorkAuthors.Value.Any(w => w.ForeignResearcherId == a.ForeignResearcherId))))
                .Where(x => x.To != null)
                .GroupBy(x => x.To, x => x.Work);

            foreach (var group in groups)
            {
                HandOver(from, group.Key, group.ToList(), deleteFiles);
            }
        }

        private void HandOver(Researcher from, Researcher to, List<Work> works, bool deleteFiles)
        {
            _logger.Info("Handing {0} shared works over from {1} to {2}", works.Count, from.Name, to.Name);

            var files = works.SelectMany(b => _mediaFileService.GetFilesByWork(b.Id)).ToList();

            // While the work is still with its old home, which the file's folder belongs to
            if (deleteFiles)
            {
                files.ForEach(f => DeleteFile(from, f));
                files.Clear();
            }

            // A file that can't be moved stays where it is and keeps its work
            SetHome(from, to, works, files);
        }

        private void SetHome(Researcher from, Researcher to, List<Work> works, List<WorkFile> files)
        {
            _workService.SetResearcher(works, to);
            _eventAggregator.PublishEvent(new WorksHandedOverEvent(works, from, to));

            if (files.Any())
            {
                // Loaded with the old home; the rename is recorded under the new one
                files.ForEach(f => f.Researcher = to);
                _renameWorkFileService.RenameFiles(files, to);
            }

            foreach (var work in _workService.GetWorks(works.Select(b => b.Id)))
            {
                _eventAggregator.PublishEvent(new WorkEditedEvent(work, work));
            }
        }

        private void DeleteFile(Researcher researcher, WorkFile file)
        {
            try
            {
                _mediaFileDeletionService.DeleteTrackFile(researcher, file);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't delete the file of a shared work: {0}", file.Path);
            }
        }
    }
}
