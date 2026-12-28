using System;
using System.Linq;
using NLog;

namespace Scholarr.Core.Books
{
    public interface ICheckIfResearcherShouldBeRefreshed
    {
        bool ShouldRefresh(Researcher researcher);
    }

    public class ShouldRefreshResearcher : ICheckIfResearcherShouldBeRefreshed
    {
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public ShouldRefreshResearcher(IWorkService workService, Logger logger)
        {
            _workService = workService;
            _logger = logger;
        }

        public bool ShouldRefresh(Researcher researcher)
        {
            if (researcher.LastInfoSync < DateTime.UtcNow.AddDays(-30))
            {
                _logger.Trace("Researcher {0} last updated more than 30 days ago, should refresh.", researcher.Name);
                return true;
            }

            if (researcher.LastInfoSync >= DateTime.UtcNow.AddHours(-12))
            {
                _logger.Trace("Researcher {0} last updated less than 12 hours ago, should not be refreshed.", researcher.Name);
                return false;
            }

            if (researcher.Metadata.Value.Status == ResearcherStatusType.Continuing && researcher.LastInfoSync < DateTime.UtcNow.AddDays(-2))
            {
                _logger.Trace("Researcher {0} is continuing and has not been refreshed in 2 days, should refresh.", researcher.Name);
                return true;
            }

            var lastWork = _workService.GetWorksByResearcher(researcher.Id).MaxBy(e => e.ReleaseDate);

            if (lastWork != null && lastWork.ReleaseDate > DateTime.UtcNow.AddDays(-30))
            {
                _logger.Trace("Last work in {0} released less than 30 days ago, should refresh.", researcher.Name);
                return true;
            }

            _logger.Trace("Researcher {0} ended long ago, should not be refreshed.", researcher.Name);
            return false;
        }
    }
}
