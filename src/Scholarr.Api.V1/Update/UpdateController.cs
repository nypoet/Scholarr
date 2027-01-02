using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.EnvironmentInfo;
using Scholarr.Core.Exceptions;
using Scholarr.Core.Update;
using Scholarr.Core.Update.History;
using Scholarr.Http;

namespace Scholarr.Api.V1.Update
{
    [V1ApiController]
    public class UpdateController : Controller
    {
        private readonly IRecentUpdateProvider _recentUpdateProvider;
        private readonly ICheckUpdateService _checkUpdateService;
        private readonly IUpdateHistoryService _updateHistoryService;

        public UpdateController(IRecentUpdateProvider recentUpdateProvider, ICheckUpdateService checkUpdateService, IUpdateHistoryService updateHistoryService)
        {
            _recentUpdateProvider = recentUpdateProvider;
            _checkUpdateService = checkUpdateService;
            _updateHistoryService = updateHistoryService;
        }

        [HttpGet]
        public List<UpdateResource> GetRecentUpdates()
        {
            List<UpdatePackage> releases;

            try
            {
                releases = _recentUpdateProvider.GetRecentUpdatePackages();
            }
            catch (Exception e)
            {
                throw new ScholarrClientException(HttpStatusCode.BadGateway, "Couldn't ask GitHub for new releases: {0}", e.Message);
            }

            var resources = releases.OrderByDescending(u => u.Version)
                                                 .ToResource();

            if (resources.Any())
            {
                var first = resources.First();
                first.Latest = true;

                if (_checkUpdateService.AvailableUpdate()?.Version == first.Version)
                {
                    first.Installable = true;
                }

                var installed = resources.SingleOrDefault(r => r.Version == BuildInfo.Version);

                if (installed != null)
                {
                    installed.Installed = true;
                }

                var installDates = _updateHistoryService.InstalledSince(resources.Last().ReleaseDate)
                                                        .DistinctBy(v => v.Version)
                                                        .ToDictionary(v => v.Version);

                foreach (var resource in resources)
                {
                    if (installDates.TryGetValue(resource.Version, out var installDate))
                    {
                        resource.InstalledOn = installDate.Date;
                    }
                }
            }

            return resources;
        }
    }
}
