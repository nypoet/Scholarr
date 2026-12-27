using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using Scholarr.Api.V1.Calendar;
using Scholarr.Core.Books;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Calendar
{
    // The iCal feed moved to Scholarr.ics; Readarr.ics still answers until /api/v2 (#58, #54)
    [TestFixture]
    public class CalendarFeedFixture : TestBase<CalendarFeedController>
    {
        [SetUp]
        public void Setup()
        {
            var researcher = new Researcher { Id = 3, Tags = new HashSet<int>(), Metadata = new ResearcherMetadata { Name = "Thaier S. Hayajneh" } };

            var work = new Work
            {
                Id = 805,
                ResearcherId = 3,
                Title = "Securing smart contracts",
                Genres = new List<string>(),
                Versions = new List<WorkVersion> { new () { Monitored = true, Overview = "Abstract" } }
            };

            Mocker.GetMock<ICalendarService>()
                .Setup(s => s.GetEntries(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<bool>(), false))
                .Returns(new List<(Work Work, List<CalendarEntry> Entries)>
                {
                    (work, new List<CalendarEntry>
                    {
                        new (CalendarEntryType.Published, new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc)),
                        new (CalendarEntryType.ArxivVersion, new DateTime(2026, 12, 22, 16, 30, 0, DateTimeKind.Utc), 3)
                    })
                });

            Mocker.GetMock<IResearcherService>().Setup(s => s.GetResearcher(3)).Returns(researcher);
        }

        private static string Feed(IActionResult result)
        {
            return result.Should().BeOfType<ContentResult>().Subject.Content;
        }

        [Test]
        public void should_name_the_calendar_publications()
        {
            var feed = Feed(Subject.GetCalendarFeed());

            feed.Should().Contain("X-WR-CALNAME:Scholarr Publications");
            feed.Should().Contain("UID:Scholarr_work_805");
            feed.Should().Contain("SUMMARY:Thaier S. Hayajneh - Securing smart contracts");
            feed.Should().Contain("DTSTART;VALUE=DATE:20261219");
            feed.Should().Contain("Securing smart contracts (published)");
            feed.Should().Contain("UID:Scholarr_work_805_v3");
            feed.Should().Contain("DTSTART;VALUE=DATE:20261222");
            feed.Should().Contain("Securing smart contracts (arXiv v3)");
            feed.Should().NotContain("Book");
        }

        [Test]
        public void readarr_address_should_return_the_same_feed()
        {
            Feed(Subject.GetDeprecatedCalendarFeed(3, 14, "", true)).Should().Contain("UID:Scholarr_work_805");

            Mocker.GetMock<ICalendarService>().Verify(s => s.GetEntries(It.IsAny<DateTime>(), It.IsAny<DateTime>(), true, false), Times.Once());
        }

        [Test]
        public void should_answer_at_both_addresses_and_document_only_the_new_one()
        {
            Route(nameof(CalendarFeedController.GetCalendarFeed)).Should().Be("Scholarr.ics");
            Route(nameof(CalendarFeedController.GetDeprecatedCalendarFeed)).Should().Be("Readarr.ics");

            typeof(CalendarFeedController).GetMethod(nameof(CalendarFeedController.GetDeprecatedCalendarFeed))
                .GetCustomAttribute<ApiExplorerSettingsAttribute>().IgnoreApi.Should().BeTrue();
            typeof(CalendarFeedController).GetMethod(nameof(CalendarFeedController.GetCalendarFeed))
                .GetCustomAttribute<ApiExplorerSettingsAttribute>().Should().BeNull();
        }

        private static string Route(string method)
        {
            return typeof(CalendarFeedController).GetMethod(method).GetCustomAttributes<HttpGetAttribute>().Single().Template;
        }
    }
}
