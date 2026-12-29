using System;
using System.Collections.Generic;
using System.Linq;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Notifications.Zotero
{
    public class Zotero : NotificationBase<ZoteroSettings>
    {
        private readonly IZoteroProxy _proxy;
        private readonly IZoteroService _zoteroService;
        private readonly Logger _logger;

        public Zotero(IZoteroProxy proxy, IZoteroService zoteroService, Logger logger)
        {
            _proxy = proxy;
            _zoteroService = zoteroService;
            _logger = logger;
        }

        public override string Name => "Zotero";
        public override string Link => "https://www.zotero.org/";

        public override void OnReleaseImport(WorkDownloadMessage message)
        {
            try
            {
                if (_zoteroService.Send(Settings, new List<int> { message.Work.Id }).ContainsValue(ZoteroResult.Refused))
                {
                    throw new ZoteroException("Zotero didn't accept the paper");
                }
            }
            catch (Exception)
            {
                // So that the user knows which one to send with the button
                _logger.Warn("{0} was imported, but not sent to Zotero", message.Work.Title);
                throw;
            }
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            try
            {
                if (_proxy.GetLibraries(Settings).All(l => l.Value != (Settings.Library ?? string.Empty)))
                {
                    failures.Add(new ValidationFailure("Library", "The key may not change this library, or the collection is gone"));
                }
            }
            catch (ZoteroException e)
            {
                _logger.Warn(e, "Zotero test failed");
                failures.Add(new ValidationFailure("ApiKey", e.Message));
            }
            catch (Exception e)
            {
                _logger.Warn(e, "Zotero test failed");
                failures.Add(new ValidationFailure(string.Empty, "Couldn't reach Zotero: " + e.Message));
            }

            return new ValidationResult(failures);
        }

        public override object RequestAction(string action, IDictionary<string, string> query)
        {
            if (action != "getLibraries")
            {
                return new { };
            }

            var libraries = Settings.ApiKey.IsNullOrWhiteSpace() ? new List<ZoteroLibrary>() : _proxy.GetLibraries(Settings);

            return new { options = libraries.Select(l => new { value = l.Value, name = l.Name }) };
        }
    }
}
