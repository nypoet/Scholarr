using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Scholarr.Common.Instrumentation.Extensions;
using Scholarr.Core.Messaging.Commands;

namespace Scholarr.Core.Notifications.Zotero
{
    // Sends the papers the user picked (#157)
    public class SendToZoteroService : IExecute<SendToZoteroCommand>
    {
        private readonly INotificationFactory _notificationFactory;
        private readonly INotificationStatusService _notificationStatusService;
        private readonly IZoteroService _zoteroService;
        private readonly Logger _logger;

        public SendToZoteroService(INotificationFactory notificationFactory, INotificationStatusService notificationStatusService, IZoteroService zoteroService, Logger logger)
        {
            _notificationFactory = notificationFactory;
            _notificationStatusService = notificationStatusService;
            _zoteroService = zoteroService;
            _logger = logger;
        }

        public void Execute(SendToZoteroCommand message)
        {
            if (_notificationFactory.Find(message.NotificationId)?.Settings is not ZoteroSettings settings)
            {
                throw new CommandFailedException("This Zotero connection doesn't exist any more");
            }

            var ids = message.WorkIds.Distinct().ToList();
            var results = new List<ZoteroResult>();

            try
            {
                foreach (var batch in ids.Chunk(ZoteroService.BatchSize))
                {
                    _logger.ProgressInfo("Sending papers to Zotero: {0} of {1}", results.Count, ids.Count);
                    results.AddRange(_zoteroService.Send(settings, batch.ToList()).Values);
                }

                _notificationStatusService.RecordSuccess(message.NotificationId);
            }
            catch (Exception e)
            {
                _notificationStatusService.RecordFailure(message.NotificationId);

                throw new CommandFailedException($"Couldn't send all papers to Zotero: {e.Message.TrimEnd('.')}. {Summary(results)}", e);
            }

            if (results.Contains(ZoteroResult.Refused))
            {
                throw new CommandFailedException($"Zotero didn't accept some papers, see System > Log Files. {Summary(results)}");
            }

            _logger.ProgressInfo("Zotero: {0}", Summary(results));
        }

        private static string Summary(List<ZoteroResult> results)
        {
            int Count(ZoteroResult result) => results.Count(r => r == result);

            var refused = Count(ZoteroResult.Refused);

            return $"{Count(ZoteroResult.Added)} added, {Count(ZoteroResult.FilledIn)} filled in, {Count(ZoteroResult.Complete)} already complete" + (refused > 0 ? $", {refused} not accepted" : string.Empty);
        }
    }
}
