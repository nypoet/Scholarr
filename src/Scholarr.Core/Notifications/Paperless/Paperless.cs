using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Notifications.Paperless
{
    public class Paperless : NotificationBase<PaperlessSettings>
    {
        private static readonly string[] NeededRights =
        {
            "add_document", "view_document", "view_paperlesstask",
            "add_correspondent", "view_correspondent", "add_documenttype", "view_documenttype",
            "add_tag", "view_tag", "add_customfield", "view_customfield"
        };

        private readonly IPaperlessProxy _proxy;
        private readonly IPaperlessService _paperlessService;
        private readonly Logger _logger;

        public Paperless(IPaperlessProxy proxy, IPaperlessService paperlessService, Logger logger)
        {
            _proxy = proxy;
            _paperlessService = paperlessService;
            _logger = logger;
        }

        public override string Name => "Paperless-ngx";
        public override string Link => "https://docs.paperless-ngx.com/";

        public override void OnReleaseImport(WorkDownloadMessage message)
        {
            // It is the same paper, so not a new document (#161)
            if (message.OldFiles.Any(f => _paperlessService.WasSent(Settings, Definition.Id, message.Work.Id, f.Id)))
            {
                _logger.Info("{0} has a better PDF now, but Paperless-ngx keeps the earlier one", message.Work.Title);
                return;
            }

            Exception failure = null;

            foreach (var file in message.WorkFiles.Where(f => Path.GetExtension(f.Path).Equals(".pdf", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    _paperlessService.Send(Settings, Definition.Id, message.Work, file);
                }
                catch (Exception e)
                {
                    failure ??= e;
                }
            }

            if (failure != null)
            {
                _logger.Warn("{0} was imported, but not sent to Paperless-ngx", message.Work.Title);
                ExceptionDispatchInfo.Capture(failure).Throw();
            }
        }

        public override void ProcessQueue()
        {
            _paperlessService.CheckTasks(Settings, Definition.Id);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            try
            {
                var missing = NeededRights.Except(_proxy.GetRights(Settings)).ToList();

                if (missing.Any())
                {
                    failures.Add(new ValidationFailure("ApiKey", "The token's user needs more rights in Paperless-ngx: " + missing.Join(", ")));
                }
            }
            catch (PaperlessException e)
            {
                _logger.Warn(e, "Paperless-ngx test failed");
                failures.Add(new ValidationFailure(e.Message.Contains("token") ? "ApiKey" : "BaseUrl", e.Message));
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Paperless-ngx test failed");
                failures.Add(new ValidationFailure("BaseUrl", "Couldn't reach Paperless-ngx: " + e.Message));
            }

            return new ValidationResult(failures);
        }
    }
}
