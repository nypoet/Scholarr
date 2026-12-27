using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Api.V1.Books;
using Scholarr.Core.Books;
using Scholarr.Core.DecisionEngine.Specifications;
using Scholarr.Core.MediaCover;
using Scholarr.Core.ResearcherStats;
using Scholarr.Http;
using Scholarr.Http.Extensions;
using Scholarr.SignalR;

namespace Scholarr.Api.V1.Calendar
{
    [V1ApiController]
    public class CalendarController : BookControllerWithSignalR
    {
        private readonly ICalendarService _calendarService;

        public CalendarController(IWorkService workService,
                              ICalendarService calendarService,
                              ICollectionWorkLinkService collectionWorkLinkService,
                              IResearcherStatisticsService researcherStatisticsService,
                              IMapCoversToLocal coverMapper,
                              IUpgradableSpecification upgradableSpecification,
                              IBroadcastSignalRMessage signalRBroadcaster)
        : base(workService, collectionWorkLinkService, researcherStatisticsService, coverMapper, upgradableSpecification, signalRBroadcaster)
        {
            _calendarService = calendarService;
        }

        [HttpGet]
        public List<BookResource> GetCalendar(DateTime? start, DateTime? end, bool unmonitored = false, bool includeAuthor = false, bool byDateFound = false, bool includeVersions = false)
        {
            //TODO: Add Book Image support to BookControllerWithSignalR
            var includeWorkImages = Request.GetBooleanQueryParameter("includeBookImages");

            var startUse = start ?? DateTime.Today;
            var endUse = end ?? DateTime.Today.AddDays(2);

            if (includeVersions)
            {
                var found = _calendarService.GetEntries(startUse, endUse, unmonitored, byDateFound);
                var works = MapToResource(found.Select(x => x.Work).ToList(), includeAuthor);

                for (var i = 0; i < works.Count; i++)
                {
                    works[i].CalendarEntries = found[i].Entries.ConvertAll(e => e.ToResource());
                }

                return works.OrderBy(w => w.CalendarEntries.Min(e => e.Date)).ToList();
            }

            if (byDateFound)
            {
                return MapToResource(_workService.WorksFoundBetweenDates(startUse, endUse, unmonitored), includeAuthor).OrderBy(e => e.Added).ToList();
            }

            var resources = MapToResource(_workService.WorksBetweenDates(startUse, endUse, unmonitored), includeAuthor);

            return resources.OrderBy(e => e.ReleaseDate).ToList();
        }
    }
}
