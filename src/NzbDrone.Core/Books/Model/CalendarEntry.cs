using System;

namespace NzbDrone.Core.Books
{
    public enum CalendarEntryType
    {
        // The work, on its publication date
        Work,

        // The work, on the day Scholarr found it
        Found,

        // The journal or conference version of a work that also has an arXiv version
        Published,

        // The newest arXiv version; arXiv's dates of the ones before it are not kept
        ArxivVersion
    }

    // A day on which the calendar lists a work (#114)
    public class CalendarEntry
    {
        public CalendarEntry(CalendarEntryType type, DateTime date, int? arxivVersion = null)
        {
            Type = type;
            Date = date;
            ArxivVersion = arxivVersion;
        }

        public CalendarEntryType Type { get; }
        public DateTime Date { get; }
        public int? ArxivVersion { get; }
    }
}
