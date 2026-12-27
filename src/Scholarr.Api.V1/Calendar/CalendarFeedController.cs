using System;
using System.Collections.Generic;
using System.Linq;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using Microsoft.AspNetCore.Mvc;
using Scholarr.Common.Extensions;
using Scholarr.Core.Books;
using Scholarr.Core.Tags;
using Scholarr.Http;

namespace Scholarr.Api.V1.Calendar
{
    [V1FeedController("calendar")]
    public class CalendarFeedController : Controller
    {
        // Calendar apps show this name; the events are works on their publication
        // dates (#58), and new versions of them (#114)
        public const string CalendarName = "Scholarr Publications";

        private readonly ICalendarService _calendarService;
        private readonly IResearcherService _researcherService;
        private readonly ITagService _tagService;

        public CalendarFeedController(ICalendarService calendarService, IResearcherService researcherService, ITagService tagService)
        {
            _calendarService = calendarService;
            _researcherService = researcherService;
            _tagService = tagService;
        }

        // Readarr's address, kept so calendars already subscribed keep working until /api/v2 (#54)
        [HttpGet("Readarr.ics")]
        [ApiExplorerSettings(IgnoreApi = true)]
        public IActionResult GetDeprecatedCalendarFeed(int pastDays = 7, int futureDays = 28, string tagList = "", bool unmonitored = false)
        {
            return GetCalendarFeed(pastDays, futureDays, tagList, unmonitored);
        }

        [HttpGet("Scholarr.ics")]
        public IActionResult GetCalendarFeed(int pastDays = 7, int futureDays = 28, string tagList = "", bool unmonitored = false)
        {
            var start = DateTime.Today.AddDays(-pastDays);
            var end = DateTime.Today.AddDays(futureDays);
            var tags = new List<int>();

            if (tagList.IsNotNullOrWhiteSpace())
            {
                tags.AddRange(tagList.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
            }

            var works = _calendarService.GetEntries(start, end, unmonitored, false);
            var calendar = new Ical.Net.Calendar
            {
                ProductId = "-//Scholarr//Scholarr//EN"
            };

            calendar.AddProperty(new CalendarProperty("NAME", CalendarName));
            calendar.AddProperty(new CalendarProperty("X-WR-CALNAME", CalendarName));

            foreach (var (work, entry) in works.SelectMany(w => w.Entries.Select(e => (w.Work, e))).OrderBy(x => x.e.Date))
            {
                var researcher = _researcherService.GetResearcher(work.ResearcherId); // Temp fix TODO: Figure out why Work.Researcher is not populated during WorksBetweenDates Query

                if (tags.Any() && tags.None(researcher.Tags.Contains))
                {
                    continue;
                }

                var occurrence = calendar.Create<CalendarEvent>();
                occurrence.Uid = "Scholarr_work_" + work.Id + (entry.ArxivVersion == null ? string.Empty : "_v" + entry.ArxivVersion);

                //occurrence.Status = book.HasFile ? EventStatus.Confirmed : EventStatus.Tentative;
                occurrence.Description = work.Versions.Value.ShownOverview();
                occurrence.Categories = work.Genres;

                occurrence.Start = new CalDateTime(entry.Date.Date) { HasTime = false };
                occurrence.End = occurrence.Start;
                occurrence.IsAllDay = true;

                occurrence.Summary = $"{researcher.Name} - {work.Title}" + entry.Type switch
                {
                    CalendarEntryType.ArxivVersion => $" (arXiv v{entry.ArxivVersion})",
                    CalendarEntryType.Published => " (published)",
                    _ => string.Empty
                };
            }

            var serializer = (IStringSerializer)new SerializerFactory().Build(calendar.GetType(), new SerializationContext());
            var icalendar = serializer.SerializeToString(calendar);

            return Content(icalendar, "text/calendar");
        }
    }
}
