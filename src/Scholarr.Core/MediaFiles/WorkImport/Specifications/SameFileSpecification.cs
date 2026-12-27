using System.Linq;
using NLog;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.Parser.Model;

namespace Scholarr.Core.MediaFiles.WorkImport.Specifications
{
    public class SameFileSpecification : IImportDecisionEngineSpecification<LocalWork>
    {
        private readonly Logger _logger;

        public SameFileSpecification(Logger logger)
        {
            _logger = logger;
        }

        public Decision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var workFiles = localWork.Work?.WorkFiles?.Value;

            if (workFiles == null || !workFiles.Any())
            {
                _logger.Debug("No existing book file, skipping");
                return Decision.Accept();
            }

            foreach (var workFile in workFiles)
            {
                if (workFile == null)
                {
                    var work = localWork.Work;
                    _logger.Trace("Unable to get book file details from the DB. BookId: {0}", work.Id);

                    return Decision.Accept();
                }

                if (workFile.Size == localWork.Size)
                {
                    _logger.Debug("'{0}' Has the same filesize as existing file", localWork.Path);
                    return Decision.Reject("Has the same filesize as existing file");
                }
            }

            return Decision.Accept();
        }
    }
}
