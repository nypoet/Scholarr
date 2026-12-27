using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using FluentValidation.Results;
using NLog;
using Scholarr.Common.Extensions;

namespace Scholarr.Core.Notifications.Kavita;

public class Kavita : NotificationBase<KavitaSettings>
{
    private readonly IKavitaService _kavitaService;
    private readonly Logger _logger;

    public Kavita(IKavitaService kavitaService, Logger logger)
    {
        _kavitaService = kavitaService;
        _logger = logger;
    }

    public override string Link => "https://www.kavitareader.com/";

    public override void OnReleaseImport(WorkDownloadMessage message)
    {
        var allPaths = message.BookFiles.Select(v => v.Path).Distinct();
        var path = Directory.GetParent(allPaths.First())?.FullName;
        Notify(Settings, WORK_DOWNLOADED_TITLE_BRANDED, path);
    }

    public override void OnWorkDelete(WorkDeleteMessage deleteMessage)
    {
        var allPaths = deleteMessage.Work.BookFiles.Value.Select(v => v.Path).Distinct();
        var path = Directory.GetParent(allPaths.First())?.FullName;
        Notify(Settings, WORK_FILE_DELETED_TITLE_BRANDED, path);
    }

    public override void OnWorkFileDelete(WorkFileDeleteMessage message)
    {
        Notify(Settings, WORK_FILE_DELETED_TITLE_BRANDED, Directory.GetParent(message.WorkFile.Path)?.FullName);
    }

    public override string Name => "Kavita";

    public override ValidationResult Test()
    {
        var failures = new List<ValidationFailure>();

        failures.AddIfNotNull(_kavitaService.Test(Settings, "Success! Kavita has been successfully configured!"));

        return new ValidationResult(failures);
    }

    private void Notify(KavitaSettings settings, string header, string message)
    {
        try
        {
            if (Settings.Notify)
            {
                _kavitaService.Notify(Settings, $"{header} - {message}");
            }
        }
        catch (SocketException ex)
        {
            var logMessage = $"Unable to connect to Subsonic Host: {Settings.Host}:{Settings.Port}";
            _logger.Debug(ex, logMessage);
        }
    }
}
