using System;
using System.IO;
using Scholarr.Common.Extensions;
using Scholarr.Core.Organizer;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.Books
{
    public interface IBuildResearcherPaths
    {
        string BuildPath(Researcher researcher, bool useExistingRelativeFolder);
    }

    public class ResearcherPathBuilder : IBuildResearcherPaths
    {
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IRootFolderService _rootFolderService;

        public ResearcherPathBuilder(IBuildFileNames fileNameBuilder, IRootFolderService rootFolderService)
        {
            _fileNameBuilder = fileNameBuilder;
            _rootFolderService = rootFolderService;
        }

        public string BuildPath(Researcher researcher, bool useExistingRelativeFolder)
        {
            if (researcher.RootFolderPath.IsNullOrWhiteSpace())
            {
                throw new ArgumentException("Root folder was not provided", nameof(researcher));
            }

            if (useExistingRelativeFolder && researcher.Path.IsNotNullOrWhiteSpace())
            {
                var relativePath = GetExistingRelativePath(researcher);
                return Path.Combine(researcher.RootFolderPath, relativePath);
            }

            return Path.Combine(researcher.RootFolderPath, _fileNameBuilder.GetResearcherFolder(researcher));
        }

        private string GetExistingRelativePath(Researcher researcher)
        {
            var rootFolderPath = _rootFolderService.GetBestRootFolderPath(researcher.Path);

            return rootFolderPath.GetRelativePath(researcher.Path);
        }
    }
}
