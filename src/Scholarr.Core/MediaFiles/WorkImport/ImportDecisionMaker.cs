using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using NLog;
using Scholarr.Common.Extensions;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine;
using Scholarr.Core.Download;
using Scholarr.Core.MediaFiles.WorkImport.Aggregation;
using Scholarr.Core.MediaFiles.WorkImport.Identification;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.Profiles.Qualities;
using Scholarr.Core.Qualities;
using Scholarr.Core.RootFolders;

namespace Scholarr.Core.MediaFiles.WorkImport
{
    public interface IMakeImportDecision
    {
        List<ImportDecision<LocalWork>> GetImportDecisions(List<IFileInfo> musicFiles, IdentificationOverrides idOverrides, ImportDecisionMakerInfo itemInfo, ImportDecisionMakerConfig config);
    }

    public class IdentificationOverrides
    {
        public Researcher Researcher { get; set; }
        public Work Work { get; set; }
        public WorkVersion WorkVersion { get; set; }
    }

    public class ImportDecisionMakerInfo
    {
        public DownloadClientItem DownloadClientItem { get; set; }
        public ParsedWorkInfo ParsedBookInfo { get; set; }
    }

    public class ImportDecisionMakerConfig
    {
        public FilterFilesType Filter { get; set; }
        public bool NewDownload { get; set; }
        public bool SingleRelease { get; set; }
        public bool IncludeExisting { get; set; }
        public bool AddNewResearchers { get; set; }
        public bool KeepAllWorkVersions { get; set; }

        // Read a PDF's first page to make sure it is the work (#65): downloads only, since in manual
        // import and library scans the user chose the work
        public bool CheckFirstPage { get; set; }
    }

    public class ImportDecisionMaker : IMakeImportDecision
    {
        private readonly IEnumerable<IImportDecisionEngineSpecification<LocalWork>> _trackSpecifications;
        private readonly IEnumerable<IImportDecisionEngineSpecification<LocalWorkVersion>> _workSpecifications;
        private readonly IMediaFileService _mediaFileService;
        private readonly IMetadataTagService _metadataTagService;
        private readonly IAugmentingService _augmentingService;
        private readonly IIdentificationService _identificationService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IQualityProfileService _qualityProfileService;
        private readonly IImportFileValidator _importFileValidator;
        private readonly IFirstPageCheck _firstPageCheck;
        private readonly Logger _logger;

        public ImportDecisionMaker(IEnumerable<IImportDecisionEngineSpecification<LocalWork>> trackSpecifications,
                                   IEnumerable<IImportDecisionEngineSpecification<LocalWorkVersion>> workSpecifications,
                                   IMediaFileService mediaFileService,
                                   IMetadataTagService metadataTagService,
                                   IAugmentingService augmentingService,
                                   IIdentificationService identificationService,
                                   IRootFolderService rootFolderService,
                                   IQualityProfileService qualityProfileService,
                                   IImportFileValidator importFileValidator,
                                   IFirstPageCheck firstPageCheck,
                                   Logger logger)
        {
            _trackSpecifications = trackSpecifications;
            _workSpecifications = workSpecifications;
            _mediaFileService = mediaFileService;
            _metadataTagService = metadataTagService;
            _augmentingService = augmentingService;
            _identificationService = identificationService;
            _rootFolderService = rootFolderService;
            _qualityProfileService = qualityProfileService;
            _importFileValidator = importFileValidator;
            _firstPageCheck = firstPageCheck;
            _logger = logger;
        }

        public Tuple<List<LocalWork>, List<ImportDecision<LocalWork>>> GetLocalTracks(List<IFileInfo> musicFiles, DownloadClientItem downloadClientItem, ParsedWorkInfo folderInfo, FilterFilesType filter)
        {
            var watch = new System.Diagnostics.Stopwatch();
            watch.Start();

            var files = _mediaFileService.FilterUnchangedFiles(musicFiles, filter);

            var localTracks = new List<LocalWork>();
            var decisions = new List<ImportDecision<LocalWork>>();

            _logger.Debug("Analyzing {0}/{1} files.", files.Count, musicFiles.Count);

            if (!files.Any())
            {
                return Tuple.Create(localTracks, decisions);
            }

            ParsedWorkInfo downloadClientItemInfo = null;

            if (downloadClientItem != null)
            {
                downloadClientItemInfo = Parser.Parser.ParseWorkTitle(downloadClientItem.Title);
            }

            var i = 1;
            foreach (var file in files)
            {
                _logger.ProgressInfo($"Reading file {i++}/{files.Count}");

                // Refuse a file that isn't what its name says before reading anything from it (#65)
                var invalid = _importFileValidator.Check(file);

                if (invalid != null)
                {
                    _logger.Warn("Not importing {0}: {1}", file.FullName, invalid);

                    var rejected = new LocalWork
                    {
                        DownloadClientWorkInfo = downloadClientItemInfo,
                        FolderTrackInfo = folderInfo,
                        Path = file.FullName,
                        Size = file.Length,
                        Modified = file.LastWriteTimeUtc,
                        FileTrackInfo = new ParsedTrackInfo(),
                        Quality = new QualityModel(Quality.Unknown),
                        AdditionalFile = false
                    };

                    decisions.Add(new ImportDecision<LocalWork>(rejected, new InvalidFileRejection(invalid)));
                    continue;
                }

                var fileTrackInfo = _metadataTagService.ReadTags(file);

                var localTrack = new LocalWork
                {
                    DownloadClientWorkInfo = downloadClientItemInfo,
                    FolderTrackInfo = folderInfo,
                    Path = file.FullName,
                    Part = fileTrackInfo.TrackNumbers.Any() ? fileTrackInfo.TrackNumbers.First() : 1,
                    Size = file.Length,
                    Modified = file.LastWriteTimeUtc,
                    FileTrackInfo = fileTrackInfo,
                    AdditionalFile = false
                };

                try
                {
                    // TODO fix otherfiles?
                    _augmentingService.Augment(localTrack, true);
                    localTracks.Add(localTrack);
                }
                catch (AugmentingFailedException)
                {
                    decisions.Add(new ImportDecision<LocalWork>(localTrack, new Rejection("Unable to parse file")));
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't import file. {0}", localTrack.Path);

                    decisions.Add(new ImportDecision<LocalWork>(localTrack, new Rejection("Unexpected error processing file")));
                }
            }

            _logger.Debug($"Tags parsed for {files.Count} files in {watch.ElapsedMilliseconds}ms");

            return Tuple.Create(localTracks, decisions);
        }

        public List<ImportDecision<LocalWork>> GetImportDecisions(List<IFileInfo> musicFiles, IdentificationOverrides idOverrides, ImportDecisionMakerInfo itemInfo, ImportDecisionMakerConfig config)
        {
            idOverrides = idOverrides ?? new IdentificationOverrides();
            itemInfo = itemInfo ?? new ImportDecisionMakerInfo();

            var trackData = GetLocalTracks(musicFiles, itemInfo.DownloadClientItem, itemInfo.ParsedBookInfo, config.Filter);
            var localTracks = trackData.Item1;
            var decisions = trackData.Item2;

            localTracks.ForEach(x => x.ExistingFile = !config.NewDownload);

            var releases = _identificationService.Identify(localTracks, idOverrides, config);

            foreach (var release in releases)
            {
                // make sure the appropriate quality profile is set for the release researcher
                // in case it's a new researcher
                EnsureData(release);
                release.NewDownload = config.NewDownload;

                var releaseDecision = GetDecision(release, itemInfo.DownloadClientItem);

                foreach (var localTrack in release.LocalWorks)
                {
                    if (releaseDecision.Approved)
                    {
                        decisions.AddIfNotNull(GetDecision(localTrack, itemInfo.DownloadClientItem));
                    }
                    else
                    {
                        decisions.Add(new ImportDecision<LocalWork>(localTrack, releaseDecision.Rejections.ToArray()));
                    }
                }
            }

            if (config.CheckFirstPage)
            {
                CheckFirstPages(decisions);
            }

            return decisions;
        }

        private void CheckFirstPages(List<ImportDecision<LocalWork>> decisions)
        {
            foreach (var decision in decisions.Where(d => d.Approved && d.Item.Work != null &&
                                                          d.Item.Path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)))
            {
                var reason = _firstPageCheck.Check(decision.Item.Path, decision.Item.Work);

                if (reason != null)
                {
                    _logger.Warn("{0} doesn't look like the work: {1}", decision.Item.Path, reason);
                    decision.Reject(new InvalidFileRejection(reason));
                }
            }
        }

        private void EnsureData(LocalWorkVersion workVersion)
        {
            if (workVersion.WorkVersion != null && workVersion.WorkVersion.Work.Value.Researcher.Value.QualityProfileId == 0)
            {
                var rootFolder = _rootFolderService.GetBestRootFolder(workVersion.LocalWorks.First().Path);
                var qualityProfile = _qualityProfileService.Get(rootFolder.DefaultQualityProfileId);

                var researcher = workVersion.WorkVersion.Work.Value.Researcher.Value;
                researcher.QualityProfileId = qualityProfile.Id;
                researcher.QualityProfile = qualityProfile;
            }
        }

        private ImportDecision<LocalWorkVersion> GetDecision(LocalWorkVersion localWorkVersion, DownloadClientItem downloadClientItem)
        {
            ImportDecision<LocalWorkVersion> decision = null;

            if (localWorkVersion.WorkVersion == null)
            {
                decision = new ImportDecision<LocalWorkVersion>(localWorkVersion, new Rejection($"Couldn't find similar book for {localWorkVersion}"));
            }
            else
            {
                var reasons = _workSpecifications.Select(c => EvaluateSpec(c, localWorkVersion, downloadClientItem))
                    .Where(c => c != null);

                decision = new ImportDecision<LocalWorkVersion>(localWorkVersion, reasons.ToArray());
            }

            if (decision == null)
            {
                _logger.Error("Unable to make a decision on {0}", localWorkVersion);
            }
            else if (decision.Rejections.Any())
            {
                _logger.Debug("Book rejected for the following reasons: {0}", string.Join(", ", decision.Rejections));
            }
            else
            {
                _logger.Debug("Book accepted");
            }

            return decision;
        }

        private ImportDecision<LocalWork> GetDecision(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            ImportDecision<LocalWork> decision = null;

            if (localWork.Work == null)
            {
                decision = new ImportDecision<LocalWork>(localWork, new Rejection($"Couldn't parse book from: {localWork.FileTrackInfo}"));
            }
            else
            {
                var reasons = _trackSpecifications.Select(c => EvaluateSpec(c, localWork, downloadClientItem))
                    .Where(c => c != null);

                decision = new ImportDecision<LocalWork>(localWork, reasons.ToArray());
            }

            if (decision == null)
            {
                _logger.Error("Unable to make a decision on {0}", localWork.Path);
            }
            else if (decision.Rejections.Any())
            {
                _logger.Debug("File rejected for the following reasons: {0}", string.Join(", ", decision.Rejections));
            }
            else
            {
                _logger.Debug("File accepted");
            }

            return decision;
        }

        private Rejection EvaluateSpec<T>(IImportDecisionEngineSpecification<T> spec, T item, DownloadClientItem downloadClientItem)
        {
            try
            {
                var result = spec.IsSatisfiedBy(item, downloadClientItem);

                if (!result.Accepted)
                {
                    return new Rejection(result.Reason);
                }
            }
            catch (Exception e)
            {
                _logger.Error(e, "Couldn't evaluate decision on {0}", item);
                return new Rejection($"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }
    }
}
