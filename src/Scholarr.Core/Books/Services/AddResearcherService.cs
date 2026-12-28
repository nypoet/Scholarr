using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.EnsureThat;
using Scholarr.Common.Extensions;
using Scholarr.Core.Exceptions;
using Scholarr.Core.MetadataSource;
using Scholarr.Core.Organizer;
using Scholarr.Core.Parser;

namespace Scholarr.Core.Books
{
    public interface IAddResearcherService
    {
        Researcher AddResearcher(Researcher newResearcher, bool doRefresh = true);
        List<Researcher> AddResearchers(List<Researcher> newResearchers, bool doRefresh = true);
    }

    public class AddResearcherService : IAddResearcherService
    {
        private readonly IResearcherService _researcherService;
        private readonly IResearcherMetadataService _researcherMetadataService;
        private readonly IProvideResearcherInfo _researcherInfo;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IAddResearcherValidator _addResearcherValidator;
        private readonly Logger _logger;

        public AddResearcherService(IResearcherService researcherService,
                                IResearcherMetadataService researcherMetadataService,
                                IProvideResearcherInfo researcherInfo,
                                IBuildFileNames fileNameBuilder,
                                IAddResearcherValidator addResearcherValidator,
                                Logger logger)
        {
            _researcherService = researcherService;
            _researcherMetadataService = researcherMetadataService;
            _researcherInfo = researcherInfo;
            _fileNameBuilder = fileNameBuilder;
            _addResearcherValidator = addResearcherValidator;
            _logger = logger;
        }

        public Researcher AddResearcher(Researcher newResearcher, bool doRefresh = true)
        {
            Ensure.That(newResearcher, () => newResearcher).IsNotNull();

            newResearcher = AddSkyhookData(newResearcher);
            newResearcher = SetPropertiesAndValidate(newResearcher);

            _logger.Info("Adding Researcher {0} Path: [{1}]", newResearcher, newResearcher.Path);

            // add metadata
            _researcherMetadataService.Upsert(newResearcher.Metadata.Value);
            newResearcher.ResearcherMetadataId = newResearcher.Metadata.Value.Id;

            // add the researcher itself
            return _researcherService.AddResearcher(newResearcher, doRefresh);
        }

        public List<Researcher> AddResearchers(List<Researcher> newResearchers, bool doRefresh = true)
        {
            var added = DateTime.UtcNow;
            var researchersToAdd = new List<Researcher>();

            foreach (var s in newResearchers)
            {
                try
                {
                    var researcher = AddSkyhookData(s);
                    researcher = SetPropertiesAndValidate(researcher);
                    researcher.Added = added;
                    researchersToAdd.Add(researcher);
                }
                catch (Exception ex)
                {
                    // Catch Import Errors for now until we get things fixed up
                    _logger.Error(ex, "Failed to import id: {0} - {1}", s.Metadata.Value.ForeignResearcherId, s.Metadata.Value.Name);
                }
            }

            // add metadata
            _researcherMetadataService.UpsertMany(researchersToAdd.Select(x => x.Metadata.Value).ToList());
            researchersToAdd.ForEach(x => x.ResearcherMetadataId = x.Metadata.Value.Id);

            return _researcherService.AddResearchers(researchersToAdd, doRefresh);
        }

        private Researcher AddSkyhookData(Researcher newResearcher)
        {
            // The UI and import lists send the researcher from a search result. Save that at once;
            // the refresh queued after adding fetches the details and works in the background, so
            // adding never waits on a metadata provider (or fails because it is unreachable).
            if (newResearcher.Metadata.Value.Name.IsNotNullOrWhiteSpace())
            {
                return Stub(newResearcher);
            }

            Researcher researcher;

            try
            {
                researcher = _researcherInfo.GetResearcherInfo(newResearcher.Metadata.Value.ForeignResearcherId, false);
            }
            catch (ResearcherNotFoundException)
            {
                _logger.Error("Researcher {0} was not found in OpenAlex", newResearcher.Metadata.Value.ForeignResearcherId);

                throw new ValidationException(new List<ValidationFailure>
                {
                    new ("ForeignAuthorId", "A researcher with this ID was not found", newResearcher.Metadata.Value.ForeignResearcherId)
                });
            }

            researcher.ApplyChanges(newResearcher);

            return researcher;
        }

        private Researcher Stub(Researcher newResearcher)
        {
            var metadata = newResearcher.Metadata.Value;

            metadata.Name = metadata.Name.CleanSpaces();
            metadata.TitleSlug = metadata.TitleSlug.IsNotNullOrWhiteSpace() ? metadata.TitleSlug : metadata.ForeignResearcherId;
            metadata.SortName = metadata.SortName.IsNotNullOrWhiteSpace() ? metadata.SortName : metadata.Name.ToLower();
            metadata.NameLastFirst = metadata.NameLastFirst.IsNotNullOrWhiteSpace() ? metadata.NameLastFirst : metadata.Name.ToLastFirst();
            metadata.SortNameLastFirst = metadata.SortNameLastFirst.IsNotNullOrWhiteSpace() ? metadata.SortNameLastFirst : metadata.NameLastFirst.ToLower();

            _logger.Debug("Adding {0} from the details given; the background refresh fills in the rest", newResearcher);

            return newResearcher;
        }

        private Researcher SetPropertiesAndValidate(Researcher newResearcher)
        {
            var path = newResearcher.Path;
            if (string.IsNullOrWhiteSpace(path))
            {
                var folderName = _fileNameBuilder.GetResearcherFolder(newResearcher);
                path = Path.Combine(newResearcher.RootFolderPath, folderName);
            }

            // Disambiguate researcher path if it exists already
            if (_researcherService.ResearcherPathExists(path))
            {
                if (newResearcher.Metadata.Value.Disambiguation.IsNotNullOrWhiteSpace())
                {
                    path += $" ({newResearcher.Metadata.Value.Disambiguation})";
                }

                if (_researcherService.ResearcherPathExists(path))
                {
                    var basepath = path;
                    var i = 0;
                    do
                    {
                        i++;
                        path = basepath + $" ({i})";
                    }
                    while (_researcherService.ResearcherPathExists(path));
                }
            }

            newResearcher.Path = path;
            newResearcher.CleanName = newResearcher.Metadata.Value.Name.CleanResearcherName();
            newResearcher.Added = DateTime.UtcNow;

            if (newResearcher.AddOptions != null && newResearcher.AddOptions.Monitor == MonitorTypes.None)
            {
                newResearcher.Monitored = false;
            }

            var validationResult = _addResearcherValidator.Validate(newResearcher);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            return newResearcher;
        }
    }
}
