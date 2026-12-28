using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using NLog;
using Scholarr.Common.Disk;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Common.Extensions;
using Scholarr.Common.Http;
using Scholarr.Common.Http.Egress;
using Scholarr.Core.Books;
using Scholarr.Core.Books.Events;
using Scholarr.Core.Configuration;
using Scholarr.Core.Messaging.Events;

namespace Scholarr.Core.MediaCover
{
    public interface IMapCoversToLocal
    {
        void ConvertToLocalUrls(int entityId, MediaCoverEntity coverEntity, IEnumerable<MediaCover> covers);
        string GetCoverPath(int entityId, MediaCoverEntity coverEntity, MediaCoverTypes coverType, string extension, int? height = null);
        void EnsureWorkCovers(Work work);

        // The figure from the paper's PDF, or null (#121)
        string GetFigureUrl(int workId);
    }

    public class MediaCoverService :
        IHandleAsync<ResearcherRefreshCompleteEvent>,
        IHandleAsync<ResearcherDeletedEvent>,
        IHandleAsync<WorkDeletedEvent>,
        IMapCoversToLocal
    {
        private readonly IMediaCoverProxy _mediaCoverProxy;
        private readonly IImageResizer _resizer;
        private readonly IWorkService _workService;
        private readonly ISafeHttpClient _httpClient;
        private readonly IDiskProvider _diskProvider;
        private readonly ICoverExistsSpecification _coverExistsSpecification;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;

        private readonly string _coverRootFolder;

        // Resizing is CPU-heavy, so limit the number of concurrent resizing tasks
        private static SemaphoreSlim _semaphore = new SemaphoreSlim((int)Math.Ceiling(Environment.ProcessorCount / 2.0));

        public MediaCoverService(IMediaCoverProxy mediaCoverProxy,
                                 IImageResizer resizer,
                                 IWorkService workService,
                                 ISafeHttpClient httpClient,
                                 IDiskProvider diskProvider,
                                 IAppFolderInfo appFolderInfo,
                                 ICoverExistsSpecification coverExistsSpecification,
                                 IConfigFileProvider configFileProvider,
                                 IEventAggregator eventAggregator,
                                 Logger logger)
        {
            _mediaCoverProxy = mediaCoverProxy;
            _resizer = resizer;
            _workService = workService;
            _httpClient = httpClient;
            _diskProvider = diskProvider;
            _coverExistsSpecification = coverExistsSpecification;
            _configFileProvider = configFileProvider;
            _eventAggregator = eventAggregator;
            _logger = logger;

            _coverRootFolder = appFolderInfo.GetMediaCoverPath();
        }

        public string GetCoverPath(int entityId, MediaCoverEntity coverEntity, MediaCoverTypes coverType, string extension, int? height = null)
        {
            var heightSuffix = height.HasValue ? "-" + height.ToString() : "";

            if (coverEntity == MediaCoverEntity.Work)
            {
                return Path.Combine(GetWorkCoverPath(entityId), coverType.ToString().ToLower() + heightSuffix + GetExtension(coverType, extension));
            }

            return Path.Combine(GetResearcherCoverPath(entityId), coverType.ToString().ToLower() + heightSuffix + GetExtension(coverType, extension));
        }

        public void ConvertToLocalUrls(int entityId, MediaCoverEntity coverEntity, IEnumerable<MediaCover> covers)
        {
            if (entityId == 0)
            {
                // Researcher isn't in Scholarr yet, map via a proxy to circument referrer issues
                foreach (var mediaCover in covers)
                {
                    mediaCover.RemoteUrl = mediaCover.Url;
                    mediaCover.Url = _mediaCoverProxy.RegisterUrl(mediaCover.RemoteUrl);
                }
            }
            else
            {
                foreach (var mediaCover in covers)
                {
                    if (mediaCover.CoverType == MediaCoverTypes.Unknown)
                    {
                        continue;
                    }

                    var filePath = GetCoverPath(entityId, coverEntity, mediaCover.CoverType, mediaCover.Extension, null);

                    mediaCover.RemoteUrl = mediaCover.Url;

                    if (coverEntity == MediaCoverEntity.Work)
                    {
                        mediaCover.Url = _configFileProvider.UrlBase + @"/MediaCover/Books/" + entityId + "/" + mediaCover.CoverType.ToString().ToLower() + GetExtension(mediaCover.CoverType, mediaCover.Extension);
                    }
                    else
                    {
                        mediaCover.Url = _configFileProvider.UrlBase + @"/MediaCover/" + entityId + "/" + mediaCover.CoverType.ToString().ToLower() + GetExtension(mediaCover.CoverType, mediaCover.Extension);
                    }

                    if (_diskProvider.FileExists(filePath))
                    {
                        var lastWrite = _diskProvider.FileGetLastWrite(filePath);
                        mediaCover.Url += "?lastWrite=" + lastWrite.Ticks;
                    }
                }
            }
        }

        public string GetFigureUrl(int workId)
        {
            var path = Path.Combine(GetWorkCoverPath(workId), PaperFigureService.FileName);

            // An empty file means that the PDF has no figure
            if (workId == 0 || !_diskProvider.FileExists(path) || _diskProvider.GetFileSize(path) == 0)
            {
                return null;
            }

            return $"{_configFileProvider.UrlBase}/MediaCover/Books/{workId}/{PaperFigureService.FileName}?lastWrite={_diskProvider.FileGetLastWrite(path).Ticks}";
        }

        private string GetResearcherCoverPath(int researcherId)
        {
            return Path.Combine(_coverRootFolder, researcherId.ToString());
        }

        private string GetWorkCoverPath(int workId)
        {
            return Path.Combine(_coverRootFolder, "Books", workId.ToString());
        }

        private void EnsureResearcherCovers(Researcher researcher)
        {
            var toResize = new List<Tuple<MediaCover, bool>>();

            foreach (var cover in researcher.Metadata.Value.Images)
            {
                if (cover.CoverType == MediaCoverTypes.Unknown)
                {
                    continue;
                }

                var fileName = GetCoverPath(researcher.Id, MediaCoverEntity.Researcher, cover.CoverType, cover.Extension);
                var alreadyExists = false;

                try
                {
                    var serverFileHeaders = GetServerHeaders(cover.Url);

                    alreadyExists = _coverExistsSpecification.AlreadyExists(serverFileHeaders.LastModified, GetContentLength(serverFileHeaders), fileName);

                    if (!alreadyExists)
                    {
                        DownloadCover(researcher, cover, serverFileHeaders.LastModified ?? DateTime.Now);
                    }
                }
                catch (HttpException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", researcher, e.Message);
                }
                catch (WebException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", researcher, e.Message);
                }
                catch (SafeDownloadException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", researcher, e.Message);
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't download media cover for {0}", researcher);
                }

                toResize.Add(Tuple.Create(cover, alreadyExists));
            }

            try
            {
                _semaphore.Wait();

                foreach (var tuple in toResize)
                {
                    EnsureResizedCovers(researcher, tuple.Item1, !tuple.Item2);
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public void EnsureWorkCovers(Work work)
        {
            foreach (var cover in work.Versions.Value.Single(x => x.Monitored).Images.Where(e => e.CoverType == MediaCoverTypes.Cover))
            {
                if (cover.CoverType == MediaCoverTypes.Unknown)
                {
                    continue;
                }

                var fileName = GetCoverPath(work.Id, MediaCoverEntity.Work, cover.CoverType, cover.Extension, null);
                var alreadyExists = false;

                try
                {
                    var serverFileHeaders = GetServerHeaders(cover.Url);

                    alreadyExists = _coverExistsSpecification.AlreadyExists(serverFileHeaders.LastModified, GetContentLength(serverFileHeaders), fileName);

                    if (!alreadyExists)
                    {
                        DownloadWorkCover(work, cover, serverFileHeaders.LastModified ?? DateTime.Now);
                    }
                }
                catch (HttpException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", work, e.Message);
                }
                catch (WebException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", work, e.Message);
                }
                catch (SafeDownloadException e)
                {
                    _logger.Warn("Couldn't download media cover for {0}. {1}", work, e.Message);
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't download media cover for {0}", work);
                }
            }
        }

        private void DownloadCover(Researcher researcher, MediaCover cover, DateTime lastModified)
        {
            var fileName = GetCoverPath(researcher.Id, MediaCoverEntity.Researcher, cover.CoverType, cover.Extension);

            _logger.Info("Downloading {0} for {1}", cover.CoverType, researcher);
            Task.Run(() => _httpClient.DownloadFileAsync(cover.Url, fileName)).GetAwaiter().GetResult();

            try
            {
                _diskProvider.FileSetLastWriteTime(fileName, lastModified);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to set modified date for {0} image for researcher {1}", cover.CoverType, researcher);
            }
        }

        private void DownloadWorkCover(Work work, MediaCover cover, DateTime lastModified)
        {
            var fileName = GetCoverPath(work.Id, MediaCoverEntity.Work, cover.CoverType, cover.Extension, null);

            _logger.Info("Downloading {0} for {1}", cover.CoverType, work);
            Task.Run(() => _httpClient.DownloadFileAsync(cover.Url, fileName)).GetAwaiter().GetResult();

            try
            {
                _diskProvider.FileSetLastWriteTime(fileName, lastModified);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to set modified date for {0} image for work {1}", cover.CoverType, work);
            }
        }

        private void EnsureResizedCovers(Researcher researcher, MediaCover cover, bool forceResize, Work work = null)
        {
            var heights = GetDefaultHeights(cover.CoverType);

            foreach (var height in heights)
            {
                var mainFileName = GetCoverPath(researcher.Id, MediaCoverEntity.Researcher, cover.CoverType, cover.Extension);
                var resizeFileName = GetCoverPath(researcher.Id, MediaCoverEntity.Researcher, cover.CoverType, cover.Extension, height);

                if (forceResize || !_diskProvider.FileExists(resizeFileName) || _diskProvider.GetFileSize(resizeFileName) == 0)
                {
                    _logger.Debug("Resizing {0}-{1} for {2}", cover.CoverType, height, researcher);

                    try
                    {
                        _resizer.Resize(mainFileName, resizeFileName, height);
                    }
                    catch
                    {
                        _logger.Debug("Couldn't resize media cover {0}-{1} for researcher {2}, using full size image instead.", cover.CoverType, height, researcher);
                    }
                }
            }
        }

        private int[] GetDefaultHeights(MediaCoverTypes coverType)
        {
            switch (coverType)
            {
                default:
                    return new int[] { };

                case MediaCoverTypes.Poster:
                case MediaCoverTypes.Disc:
                case MediaCoverTypes.Cover:
                case MediaCoverTypes.Logo:
                case MediaCoverTypes.Headshot:
                    return new[] { 500, 250 };

                case MediaCoverTypes.Banner:
                    return new[] { 70, 35 };

                case MediaCoverTypes.Fanart:
                case MediaCoverTypes.Screenshot:
                    return new[] { 360, 180 };
            }
        }

        private string GetExtension(MediaCoverTypes coverType, string defaultExtension)
        {
            return coverType switch
            {
                MediaCoverTypes.Clearlogo => ".png",
                _ => defaultExtension
            };
        }

        // Cover links come from metadata, so they go through the safe downloader (#63). Some image
        // hosts refuse HEAD requests, so ask for a zero byte range instead.
        private HttpHeader GetServerHeaders(string url)
        {
            using var stream = new MemoryStream();

            return Task.Run(() => _httpClient.DownloadAsync(url, stream, "bytes=0-0")).GetAwaiter().GetResult().Headers;
        }

        private long? GetContentLength(HttpHeader headers)
        {
            var range = headers.Get("content-range");

            if (range == null)
            {
                return null;
            }

            var split = range.Split('/');
            if (split.Length == 2 && long.TryParse(split[1], out var length))
            {
                return length;
            }

            return null;
        }

        public void HandleAsync(ResearcherRefreshCompleteEvent message)
        {
            EnsureResearcherCovers(message.Researcher);

            var works = _workService.GetWorksByResearcher(message.Researcher.Id);
            foreach (var work in works)
            {
                EnsureWorkCovers(work);
            }

            _eventAggregator.PublishEvent(new MediaCoversUpdatedEvent(message.Researcher));
        }

        public void HandleAsync(ResearcherDeletedEvent message)
        {
            var path = GetResearcherCoverPath(message.Researcher.Id);
            if (_diskProvider.FolderExists(path))
            {
                _diskProvider.DeleteFolder(path, true);
            }
        }

        public void HandleAsync(WorkDeletedEvent message)
        {
            var path = GetWorkCoverPath(message.Work.Id);
            if (_diskProvider.FolderExists(path))
            {
                _diskProvider.DeleteFolder(path, true);
            }
        }
    }
}
