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
        private readonly IAuthorService _authorService;
        private readonly ITagService _tagService;

        public CalendarFeedController(ICalendarService calendarService, IAuthorService authorService, ITagService tagService)
        {
            _calendarService = calendarService;
            _authorService = authorService;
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

            foreach (var (book, entry) in works.SelectMany(w => w.Entries.Select(e => (w.Book, e))).OrderBy(x => x.e.Date))
            {
                var author = _authorService.GetAuthor(book.AuthorId); // Temp fix TODO: Figure out why Book.Author is not populated during BooksBetweenDates Query

                if (tags.Any() && tags.None(author.Tags.Contains))
                {
                    continue;
                }

                var occurrence = calendar.Create<CalendarEvent>();
                occurrence.Uid = "Scholarr_work_" + book.Id + (entry.ArxivVersion == null ? string.Empty : "_v" + entry.ArxivVersion);

                //occurrence.Status = book.HasFile ? EventStatus.Confirmed : EventStatus.Tentative;
                occurrence.Description = book.Editions.Value.Single(x => x.Monitored).Overview;
                occurrence.Categories = book.Genres;

                occurrence.Start = new CalDateTime(entry.Date.Date) { HasTime = false };
                occurrence.End = occurrence.Start;
                occurrence.IsAllDay = true;

                occurrence.Summary = $"{author.Name} - {book.Title}" + entry.Type switch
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
