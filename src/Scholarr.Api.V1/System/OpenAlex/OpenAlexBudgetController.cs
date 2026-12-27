using System;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.MetadataSource.OpenAlex;
using NzbDrone.SignalR;
using Scholarr.Http;

namespace Scholarr.Api.V1.System.OpenAlex
{
    // The OpenAlex budget block on System > Status (#83). The figures come from the headers of
    // Scholarr's last OpenAlex response (#79), so they are unknown after a restart or a reset until
    // the next request. When cached PDFs stop or metadata pauses, or either resumes, the web UI is
    // told to fetch the block again.
    [V1ApiController("system/openalex/budget")]
    public class OpenAlexBudgetController : Controller, IHandle<OpenAlexBudgetChangedEvent>
    {
        public const string SignalRName = "openalexbudget";

        private readonly IConfigFileProvider _configFileProvider;
        private readonly IOpenAlexBudget _budget;
        private readonly IBroadcastSignalRMessage _signalRBroadcaster;

        public OpenAlexBudgetController(IConfigFileProvider configFileProvider, IOpenAlexBudget budget, IBroadcastSignalRMessage signalRBroadcaster)
        {
            _configFileProvider = configFileProvider;
            _budget = budget;
            _signalRBroadcaster = signalRBroadcaster;
        }

        [HttpGet]
        public OpenAlexBudgetResource GetBudget()
        {
            if (_configFileProvider.OpenAlexApiKey.IsNullOrWhiteSpace())
            {
                return new OpenAlexBudgetResource { HasKey = false };
            }

            var current = _budget.Current;

            // Figures from before the reset no longer hold
            var fresh = current.ResetsAt.HasValue && current.ResetsAt.Value > DateTime.UtcNow;

            return new OpenAlexBudgetResource
            {
                HasKey = true,
                FreeRemainingUsd = fresh ? current.RemainingUsd : null,
                FreeLimitUsd = fresh ? current.LimitUsd : null,
                ResetsAt = fresh ? current.ResetsAt : null,
                PrepaidRemainingUsd = fresh ? current.PrepaidRemainingUsd : null,
                PrepaidSpentTodayUsd = current.PrepaidSpentTodayUsd,
                PrepaidCapUsd = current.PrepaidCapUsd,
                CachedPdfsToday = current.CachedPdfsToday,
                CachedPdfsStopped = _budget.CachedPdfsStopped,
                MetadataPaused = _budget.MetadataPaused
            };
        }

        [NonAction]
        public void Handle(OpenAlexBudgetChangedEvent message)
        {
            if (_signalRBroadcaster.IsConnected)
            {
                _signalRBroadcaster.BroadcastMessage(new SignalRMessage { Name = SignalRName, Body = new { } });
            }
        }
    }
}
