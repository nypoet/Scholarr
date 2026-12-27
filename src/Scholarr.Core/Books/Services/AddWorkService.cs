using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Core.Exceptions;
using Scholarr.Core.ImportLists.Exclusions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Books
{
    public interface IAddWorkService
    {
        Work AddWork(Work work, bool doRefresh = true);
        List<Work> AddWorks(List<Work> works, bool doRefresh = true);
    }

    public class AddWorkService : IAddWorkService
    {
        private readonly IResearcherService _researcherService;
        private readonly IAddResearcherService _addResearcherService;
        private readonly IWorkService _workService;
        private readonly IProvideWorkInfo _workInfo;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly IMergedWorks _mergedWorks;
        private readonly Logger _logger;

        public AddWorkService(IResearcherService researcherService,
                               IAddResearcherService addResearcherService,
                               IWorkService workService,
                               IProvideWorkInfo workInfo,
                               IImportListExclusionService importListExclusionService,
                               IMergedWorks mergedWorks,
                               Logger logger)
        {
            _researcherService = researcherService;
            _addResearcherService = addResearcherService;
            _workService = workService;
            _workInfo = workInfo;
            _importListExclusionService = importListExclusionService;
            _mergedWorks = mergedWorks;
            _logger = logger;
        }

        public Work AddWork(Work work, bool doRefresh = true)
        {
            _logger.Debug($"Adding book {work}");

            // A preprint merged into its published paper is in the library already (#100)
            var published = _mergedWorks.PublishedWork(work.ForeignBookId);

            if (published != null)
            {
                _logger.Info("{0} is part of {1}, which is in the library", work, published);
                return published;
            }

            work = AddSkyhookData(work);

            // we allow adding extra editions, so check if the work already exists
            var dbWork = _workService.FindById(work.ForeignBookId);
            if (dbWork != null)
            {
                work.UseDbFieldsFrom(dbWork);
            }

            // Remove any import list exclusions preventing addition
            _importListExclusionService.Delete(work.ForeignBookId);
            _importListExclusionService.Delete(work.AuthorMetadata.Value.ForeignAuthorId);

            // Note it's a manual addition so it's not deleted on next refresh
            work.AddOptions.AddType = WorkAddType.Manual;
            work.Editions.Value.Single(x => x.Monitored).ManualAdd = true;

            // Add the researcher if necessary
            var dbResearcher = _researcherService.FindById(work.AuthorMetadata.Value.ForeignAuthorId);
            if (dbResearcher == null)
            {
                var researcher = work.Researcher.Value;

                researcher.Metadata.Value.ForeignAuthorId = work.AuthorMetadata.Value.ForeignAuthorId;

                dbResearcher = _addResearcherService.AddResearcher(researcher, false);
            }

            work.Researcher = dbResearcher;
            work.AuthorMetadataId = dbResearcher.AuthorMetadataId;
            _workService.AddWork(work, doRefresh);

            return work;
        }

        public List<Work> AddWorks(List<Work> works, bool doRefresh = true)
        {
            var added = DateTime.UtcNow;
            var addedWorks = new List<Work>();

            foreach (var a in works)
            {
                a.Added = added;
                try
                {
                    addedWorks.Add(AddWork(a, doRefresh));
                }
                catch (Exception ex)
                {
                    // Could be a bad id from an import list
                    _logger.Error(ex, "Failed to import id: {0} - {1}", a.ForeignBookId, a.Title);
                }
            }

            return addedWorks;
        }

        private Work AddSkyhookData(Work newWork)
        {
            if (CanStub(newWork))
            {
                return Stub(newWork);
            }

            // An import list may name only the work; then the version OpenAlexMapper picked stays monitored (#102)
            var workVersionId = newWork.Editions.Value.SingleOrDefault(x => x.Monitored)?.ForeignEditionId;

            Tuple<string, Work, List<ResearcherMetadata>> tuple = null;
            try
            {
                tuple = _workInfo.GetWorkInfo(newWork.ForeignBookId);
            }
            catch (WorkNotFoundException)
            {
                _logger.Error("Work {0} was not found in OpenAlex", newWork.ForeignBookId);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("ForeignBookId", "A work with this ID was not found", newWork.ForeignBookId)
                                              });
            }

            newWork.UseMetadataFrom(tuple.Item2);
            newWork.Added = DateTime.UtcNow;

            newWork.Editions = tuple.Item2.Editions.Value;

            if (workVersionId != null)
            {
                newWork.Editions.Value.ForEach(x => x.Monitored = false);
                newWork.Editions.Value.Single(x => x.ForeignEditionId == workVersionId).Monitored = true;
            }

            var metadata = tuple.Item3.FirstOrDefault(x => x.ForeignAuthorId == tuple.Item1);
            newWork.AuthorMetadata = metadata;

            return newWork;
        }

        // A search result carries the title, a researcher and the version to monitor: enough to
        // save the work at once. The refresh that adding starts fills in the rest.
        private static bool CanStub(Work newWork)
        {
            return newWork.Title.IsNotNullOrWhiteSpace() &&
                   newWork.AuthorMetadata?.Value?.ForeignAuthorId.IsNotNullOrWhiteSpace() == true &&
                   newWork.AuthorMetadata.Value.Name.IsNotNullOrWhiteSpace() &&
                   newWork.Editions?.Value?.Count(x => x.Monitored) == 1;
        }

        private Work Stub(Work newWork)
        {
            newWork.Title = newWork.Title.CleanSpaces();
            newWork.CleanTitle = newWork.Title.CleanResearcherName();
            newWork.TitleSlug = newWork.TitleSlug.IsNotNullOrWhiteSpace() ? newWork.TitleSlug : newWork.ForeignBookId;
            newWork.Added = DateTime.UtcNow;

            _logger.Debug("Adding {0} from the details given; the background refresh fills in the rest", newWork);

            return newWork;
        }
    }
}
