using System;
using NzbDrone.Core.Books;

namespace Scholarr.Api.V1.Calendar
{
    public class CalendarEntryResource
    {
        public CalendarEntryType Type { get; set; }
        public DateTime Date { get; set; }
        public int? ArxivVersion { get; set; }
    }

    public static class CalendarEntryResourceMapper
    {
        public static CalendarEntryResource ToResource(this CalendarEntry model)
        {
            return new CalendarEntryResource
            {
                Type = model.Type,
                Date = model.Date,
                ArxivVersion = model.ArxivVersion
            };
        }
    }
}
