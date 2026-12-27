using System.Collections.Generic;
using System.IO;
using System.Linq;
using Scholarr.Common;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Extras.Files;

namespace Scholarr.Core.Extras
{
    public abstract class ImportExistingExtraFilesBase<TExtraFile> : IImportExistingExtraFiles
        where TExtraFile : ExtraFile, new()
    {
        private readonly IExtraFileService<TExtraFile> _extraFileService;

        public ImportExistingExtraFilesBase(IExtraFileService<TExtraFile> extraFileService)
        {
            _extraFileService = extraFileService;
        }

        public abstract int Order { get; }
        public abstract IEnumerable<ExtraFile> ProcessFiles(Researcher researcher, List<string> filesOnDisk, List<string> importedFiles);

        public virtual ImportExistingExtraFileFilterResult<TExtraFile> FilterAndClean(Researcher researcher, List<string> filesOnDisk, List<string> importedFiles)
        {
            var researcherFiles = _extraFileService.GetFilesByResearcher(researcher.Id);

            Clean(researcher, filesOnDisk, importedFiles, researcherFiles);

            return Filter(researcher, filesOnDisk, importedFiles, researcherFiles);
        }

        private ImportExistingExtraFileFilterResult<TExtraFile> Filter(Researcher researcher, List<string> filesOnDisk, List<string> importedFiles, List<TExtraFile> researcherFiles)
        {
            var previouslyImported = researcherFiles.IntersectBy(s => Path.Combine(researcher.Path, s.RelativePath), filesOnDisk, f => f, PathEqualityComparer.Instance).ToList();
            var filteredFiles = filesOnDisk.Except(previouslyImported.Select(f => Path.Combine(researcher.Path, f.RelativePath)).ToList(), PathEqualityComparer.Instance)
                                           .Except(importedFiles, PathEqualityComparer.Instance)
                                           .ToList();

            // Return files that are already imported so they aren't imported again by other importers.
            // Filter out files that were previously imported and as well as ones imported by other importers.
            return new ImportExistingExtraFileFilterResult<TExtraFile>(previouslyImported, filteredFiles);
        }

        private void Clean(Researcher researcher, List<string> filesOnDisk, List<string> importedFiles, List<TExtraFile> researcherFiles)
        {
            var alreadyImportedFileIds = researcherFiles.IntersectBy(f => Path.Combine(researcher.Path, f.RelativePath), importedFiles, i => i, PathEqualityComparer.Instance)
                .Select(f => f.Id);

            var deletedFiles = researcherFiles.ExceptBy(f => Path.Combine(researcher.Path, f.RelativePath), filesOnDisk, i => i, PathEqualityComparer.Instance)
                .Select(f => f.Id);

            _extraFileService.DeleteMany(alreadyImportedFileIds);
            _extraFileService.DeleteMany(deletedFiles);
        }
    }
}
