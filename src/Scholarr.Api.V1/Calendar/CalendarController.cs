using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.AuthorStats;
using NzbDrone.Core.Books;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaCover;
using NzbDrone.SignalR;
using Scholarr.Api.V1.Books;
using Scholarr.Http;
using Scholarr.Http.Extensions;

namespace Scholarr.Api.V1.Calendar
{
    [V1ApiController]
    public class CalendarController : BookControllerWithSignalR
    {
        private readonly ICalendarService _calendarService;

        public CalendarController(IBookService bookService,
                              ICalendarService calendarService,
                              ISeriesBookLinkService seriesBookLinkService,
                              IAuthorStatisticsService authorStatisticsService,
                              IMapCoversToLocal coverMapper,
                              IUpgradableSpecification upgradableSpecification,
                              IBroadcastSignalRMessage signalRBroadcaster)
        : base(bookService, seriesBookLinkService, authorStatisticsService, coverMapper, upgradableSpecification, signalRBroadcaster)
        {
            _calendarService = calendarService;
        }

        [HttpGet]
        public List<BookResource> GetCalendar(DateTime? start, DateTime? end, bool unmonitored = false, bool includeAuthor = false, bool byDateFound = false, bool includeVersions = false)
        {
            //TODO: Add Book Image support to BookControllerWithSignalR
            var includeBookImages = Request.GetBooleanQueryParameter("includeBookImages");

            var startUse = start ?? DateTime.Today;
            var endUse = end ?? DateTime.Today.AddDays(2);

            if (includeVersions)
            {
                var found = _calendarService.GetEntries(startUse, endUse, unmonitored, byDateFound);
                var works = MapToResource(found.Select(x => x.Book).ToList(), includeAuthor);

                for (var i = 0; i < works.Count; i++)
                {
                    works[i].CalendarEntries = found[i].Entries.ConvertAll(e => e.ToResource());
                }

                return works.OrderBy(w => w.CalendarEntries.Min(e => e.Date)).ToList();
            }

            if (byDateFound)
            {
                return MapToResource(_bookService.BooksFoundBetweenDates(startUse, endUse, unmonitored), includeAuthor).OrderBy(e => e.Added).ToList();
            }

            var resources = MapToResource(_bookService.BooksBetweenDates(startUse, endUse, unmonitored), includeAuthor);

            return resources.OrderBy(e => e.ReleaseDate).ToList();
        }
    }
}
