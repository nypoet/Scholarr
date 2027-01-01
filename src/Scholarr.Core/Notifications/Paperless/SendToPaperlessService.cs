using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.MediaFiles;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Notifications.Paperless
{
    // Sends the PDFs of the papers the user picked (#162)
    public class SendToPaperlessService : IExecute<SendToPaperlessCommand>
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly INotificationStatusService _notificationStatusService;
        private readonly IWorkService _workService;
        private readonly IMediaFileService _mediaFileService;
        private readonly IPaperlessProxy _proxy;
        private readonly IPaperlessService _paperlessService;
        private readonly Logger _logger;

        public SendToPaperlessService(INotificationFactory notificationFactory, INotificationStatusService notificationStatusService, IWorkService workService, IMediaFileService mediaFileService, IPaperlessProxy proxy, IPaperlessService paperlessService, Logger logger)
        {
            _notificationFactory = notificationFactory;
            _notificationStatusService = notificationStatusService;
            _workService = workService;
            _mediaFileService = mediaFileService;
            _proxy = proxy;
            _paperlessService = paperlessService;
            _logger = logger;
        }

        public void Execute(SendToPaperlessCommand message)
        {
            if (_notificationFactory.Find(message.NotificationId)?.Settings is not PaperlessSettings settings)
            {
                throw new CommandFailedException("This Paperless-ngx connection doesn't exist any more");
            }

            var works = _workService.GetWorks(message.WorkIds.Distinct());
            var pdfs = works.SelectMany(w => _mediaFileService.GetFilesByWork(w.Id).Where(PaperlessService.IsPdf).Select(f => (Work: w, File: f))).ToList();
            var withoutPdf = works.Count - pdfs.Select(p => p.Work.Id).Distinct().Count();
            var results = new List<PaperlessResult>();
            var failed = 0;
            string reason = null;

            string Summary()
            {
                int Count(PaperlessResult result) => results.Count(r => r == result);

                return $"{Count(PaperlessResult.Sent)} added, {Count(PaperlessResult.Updated)} updated, {Count(PaperlessResult.AlreadyThere)} already there" +
                       (failed > 0 ? $", {failed} not sent" : string.Empty) +
                       (withoutPdf > 0 ? $", {withoutPdf} without a PDF" : string.Empty);
            }

            foreach (var (work, file) in pdfs)
            {
                _logger.ProgressInfo("Sending PDFs to Paperless-ngx: {0} of {1}", results.Count + failed, pdfs.Count);

                try
                {
                    results.Add(_paperlessService.Send(settings, message.NotificationId, work, file));
                }
                catch (Exception e)
                {
                    _logger.Warn(e, "Couldn't send a PDF of {0} to Paperless-ngx", work.Title);
                    failed++;
                    reason ??= e.Message.TrimEnd('.');

                    StopIfUnreachable(settings, message.NotificationId, Summary);
                }
            }

            if (failed > 0)
            {
                throw new CommandFailedException($"Couldn't send all PDFs to Paperless-ngx: {reason}. {Summary()}. System > Log Files names the papers");
            }

            if (pdfs.Any())
            {
                _notificationStatusService.RecordSuccess(message.NotificationId);
            }

            _logger.ProgressInfo("Paperless-ngx: {0}", Summary());
        }

        // One bad file shouldn't stop the others, but without Paperless each of them would wait in vain
        private void StopIfUnreachable(PaperlessSettings settings, int notificationId, Func<string> summary)
        {
            try
            {
                _proxy.GetRights(settings);
            }
            catch (Exception e)
            {
                _notificationStatusService.RecordFailure(notificationId);

                throw new CommandFailedException($"Stopped sending PDFs to Paperless-ngx: {e.Message.TrimEnd('.')}. {summary()}", e);
            }
        }
    }
}
