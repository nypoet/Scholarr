using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.IndexerSearch.Definitions;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.DecisionEngine.Specifications.RssSync
{
    public class DeletedWorkFileSpecification : IDecisionEngineSpecification
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IMediaFileService _workService;
        private readonly Logger _logger;

        public DeletedWorkFileSpecification(IDiskProvider diskProvider,
                                             IConfigService configService,
                                             IMediaFileService workService,
                                             Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _workService = workService;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Disk;
        public RejectionType Type => RejectionType.Temporary;

        public virtual Decision IsSatisfiedBy(RemoteWork subject, SearchCriteriaBase searchCriteria)
        {
            if (!_configService.AutoUnmonitorPreviouslyDownloadedWorks)
            {
                return Decision.Accept();
            }

            if (searchCriteria != null)
            {
                _logger.Debug("Skipping deleted bookfile check during search");
                return Decision.Accept();
            }

            var missingTrackFiles = subject.Works
                                             .SelectMany(v => _workService.GetFilesByWork(v.Id))
                                             .DistinctBy(v => v.Id)
                                             .Where(v => IsTrackFileMissing(subject.Researcher, v))
                                             .ToArray();

            if (missingTrackFiles.Any())
            {
                foreach (var missingTrackFile in missingTrackFiles)
                {
                    _logger.Trace("Book file {0} is missing from disk.", missingTrackFile.Path);
                }

                _logger.Debug("Files for this book exist in the database but not on disk, will be unmonitored on next diskscan. skipping.");
                return Decision.Reject("Files of this work are missing from disk");
            }

            return Decision.Accept();
        }

        private bool IsTrackFileMissing(Researcher researcher, WorkFile workFile)
        {
            return !_diskProvider.FileExists(workFile.Path);
        }
    }
}
