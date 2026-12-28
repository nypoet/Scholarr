using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Configuration;
using Scholarr.Core.Indexers;
using Scholarr.Core.Parser.Model;
using Scholarr.Core.RemotePathMappings;

namespace Scholarr.Core.Download.Clients.Direct
{
    // Scholarr's own download client for open-access links (#64): fetches the PDF through the safe
    // downloader into its download folder (by default "downloads" in Scholarr's data folder) and
    // shows it in Activity -> Queue until it is imported.
    public class Direct : DownloadClientBase<DirectSettings>
    {
        private readonly IDirectDownloadService _downloads;
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly IWorkService _workService;
        private readonly IWorkVersionService _workVersionService;

        public Direct(IDirectDownloadService downloads,
                      IAppFolderInfo appFolderInfo,
                      IWorkService workService,
                      IWorkVersionService workVersionService,
                      IConfigService configService,
                      IDiskProvider diskProvider,
                      IRemotePathMappingService remotePathMappingService,
                      Logger logger)
            : base(configService, diskProvider, remotePathMappingService, logger)
        {
            _downloads = downloads;
            _appFolderInfo = appFolderInfo;
            _workService = workService;
            _workVersionService = workVersionService;
        }

        public override string Name => "Direct";
        public override DownloadProtocol Protocol => DownloadProtocol.Direct;

        public string Folder => Settings.DownloadFolder.IsNotNullOrWhiteSpace() ?
            Settings.DownloadFolder :
            Path.Combine(_appFolderInfo.AppDataFolder, "downloads");

        public override Task<string> Download(RemoteWork remoteWork, IIndexer indexer)
        {
            var foreignWorkId = remoteWork.ParsedWorkInfo?.ForeignWorkId ?? remoteWork.Works.FirstOrDefault()?.ForeignWorkId;

            _diskProvider.EnsureFolder(Folder);

            var mdpi = Settings.UseMdpiFileServer ?
                new MdpiSource { Doi = remoteWork.Works.FirstOrDefault()?.Doi, Journal = remoteWork.Release.Origin } :
                null;

            return Task.FromResult(_downloads.Enqueue(Folder, remoteWork.Release.Title, remoteWork.Release.DownloadUrl, foreignWorkId, Settings.UseOpenAlexCachedCopy, Settings.AllowPlainHttp, mdpi, Settings.UseCrossrefLinks));
        }

        public override IEnumerable<DownloadClientItem> GetItems()
        {
            foreach (var download in _downloads.GetItems(Folder))
            {
                yield return new DownloadClientItem
                {
                    DownloadClientInfo = DownloadClientItemClientInfo.FromDownloadClient(this, false),
                    DownloadId = download.Id,
                    Category = "Scholarr",
                    Title = download.Title,
                    TotalSize = download.Size,
                    RemainingSize = download.Status == DownloadItemStatus.Completed ? 0 : download.Size,
                    OutputPath = new OsPath(download.Folder),
                    Status = download.Status,
                    Message = download.Message,
                    VersionId = download.Status == DownloadItemStatus.Completed ? FindCopy(download) : null,
                    CanBeRemoved = download.Status == DownloadItemStatus.Completed || download.Status == DownloadItemStatus.Failed,
                    CanMoveFiles = true
                };
            }
        }

        // The copy the file came from, so the import attaches it there: the work's Version with
        // the same PDF link
        private int? FindCopy(DirectDownload download)
        {
            if (download.ForeignBookId.IsNullOrWhiteSpace())
            {
                return null;
            }

            var work = _workService.FindById(download.ForeignBookId);

            if (work == null)
            {
                return null;
            }

            var copies = _workVersionService.GetWorkVersionsByWork(work.Id);

            // A Wiley API offer (#84) is the work's published version
            if (WileyTdm.IsApiLink(download.Url))
            {
                return copies.Where(e => e.VersionType == VersionType.Published).OrderByDescending(e => e.Monitored).FirstOrDefault()?.Id;
            }

            return copies.FirstOrDefault(e => e.PdfUrl == download.Url)?.Id;
        }

        public override void RemoveItem(DownloadClientItem item, bool deleteData)
        {
            _downloads.Remove(Folder, item.DownloadId);
        }

        public override DownloadClientInfo GetStatus()
        {
            // The health checks ask for this: a fresh install has no download folder yet (#71)
            EnsureDownloadFolder();

            return new DownloadClientInfo
            {
                IsLocalhost = true,
                OutputRootFolders = new List<OsPath> { new OsPath(Folder) }
            };
        }

        protected override void Test(List<ValidationFailure> failures)
        {
            EnsureDownloadFolder();

            failures.AddIfNotNull(TestFolder(Folder, "DownloadFolder"));
        }

        // Creates the download folder if it's missing. One that can't be created is left for Test
        // and the health checks to report.
        private void EnsureDownloadFolder()
        {
            try
            {
                _diskProvider.EnsureFolder(Folder);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Unable to create download folder {0}", Folder);
            }
        }
    }
}
