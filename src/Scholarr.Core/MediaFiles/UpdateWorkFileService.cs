using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.MediaFiles.Events;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MediaFiles
{
    public interface IUpdateWorkFileService
    {
        void ChangeFileDateForFile(WorkFile workFile, Researcher researcher, Work work);
    }

    public class UpdateWorkFileService : IUpdateWorkFileService,
                                            IHandle<ResearcherScannedEvent>
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IWorkService _workService;
        private readonly IConfigService _configService;
        private readonly Logger _logger;
        private static readonly DateTime EpochTime = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public UpdateWorkFileService(IDiskProvider diskProvider,
                                      IConfigService configService,
                                      IWorkService workService,
                                      Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _workService = workService;
            _logger = logger;
        }

        public void ChangeFileDateForFile(WorkFile workFile, Researcher researcher, Work work)
        {
            ChangeFileDate(workFile, work);
        }

        private bool ChangeFileDate(WorkFile workFile, Work work)
        {
            var workFilePath = workFile.Path;

            switch (_configService.FileDate)
            {
                case FileDateType.WorkReleaseDate:
                    {
                        if (!work.ReleaseDate.HasValue)
                        {
                            _logger.Debug("Could not create valid date to change file [{0}]", workFilePath);
                            return false;
                        }

                        var relDate = work.ReleaseDate.Value;

                        // avoiding false +ve checks and set date skewing by not using UTC (Windows)
                        var oldDateTime = _diskProvider.FileGetLastWrite(workFilePath);

                        if (OsInfo.IsNotWindows && relDate < EpochTime)
                        {
                            _logger.Debug("Setting date of file to 1970-01-01 as actual airdate is before that time and will not be set properly");
                            relDate = EpochTime;
                        }

                        if (!DateTime.Equals(relDate, oldDateTime))
                        {
                            try
                            {
                                _diskProvider.FileSetLastWriteTime(workFilePath, relDate);
                                _logger.Debug("Date of file [{0}] changed from '{1}' to '{2}'", workFilePath, oldDateTime, relDate);

                                return true;
                            }
                            catch (Exception ex)
                            {
                                _logger.Warn(ex, "Unable to set date of file [" + workFilePath + "]");
                            }
                        }

                        return false;
                    }
            }

            return false;
        }

        public void Handle(ResearcherScannedEvent message)
        {
            if (_configService.FileDate == FileDateType.None)
            {
                return;
            }

            var works = _workService.GetResearcherWorksWithFiles(message.Researcher);

            var workFiles = new List<WorkFile>();
            var updated = new List<WorkFile>();

            foreach (var work in works)
            {
                var files = work.WorkFiles.Value;
                foreach (var file in files)
                {
                    workFiles.Add(file);
                    if (ChangeFileDate(file, work))
                    {
                        updated.Add(file);
                    }
                }
            }

            if (updated.Any())
            {
                _logger.ProgressDebug("Changed file date for {0} files of {1} in {2}", updated.Count, workFiles.Count, message.Researcher.Name);
            }
            else
            {
                _logger.ProgressDebug("No file dates changed for {0}", message.Researcher.Name);
            }
        }
    }
}
